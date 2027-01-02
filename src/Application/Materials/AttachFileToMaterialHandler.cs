using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Slučaj upotrebe: vezivanje jedne datoteke za materijal (ST-009, US-06).
/// Poslovno pravilo: prilog se vezuje za materijal tek kada je datoteka uspešno sačuvana.
/// Redosled je zato uvek: provera ulaza i materijala → čuvanje sadržaja u skladištu →
/// tek onda zapis priloga. Ako čuvanje ne uspe, vraća se greška skladišta i zapis se ne pravi.
/// Ako čuvanje uspe, a upis zapisa ne uspe, sačuvani sadržaj se briše (US-06, tačka 2).
/// Ograničenje tipa i veličine (US-05): nedozvoljen tip se odbija pre čuvanja, a veličina
/// se proverava na stvarno pročitanim bajtovima, pa prevelika datoteka ne ostaje u skladištu.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka.
/// NAPOMENA: provera pripadnosti nastavnom osoblju izvođenja (ST-005) i prijava rezultata
/// po datoteci za više datoteka (US-06, tačka 3) nisu deo ovog koraka.
/// </summary>
public sealed class AttachFileToMaterialHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IMaterialAttachmentRepository _attachments;
    private readonly IAttachmentFileStorage _storage;
    private readonly AttachmentUploadPolicy _policy;

    public AttachFileToMaterialHandler(
        IMaterialRepository materials,
        IMaterialAttachmentRepository attachments,
        IAttachmentFileStorage storage,
        AttachmentUploadPolicy policy)
    {
        _materials = materials;
        _attachments = attachments;
        _storage = storage;
        _policy = policy;
    }

    /// <summary>
    /// Uspeh nosi identifikator novog priloga. Mogući kodovi greške:
    /// <c>prilog.validacija</c> (nedostaje naziv ili tip, pre bilo kakvog upisa u skladište),
    /// <c>prilog.tip_nije_dozvoljen</c> i <c>prilog.prevelik</c> (US-05; tada nema ni zapisa
    /// ni sačuvanog sadržaja), <c>materijal.nije_pronadjen</c> (sadržaj se ne čuva),
    /// <c>prilog.cuvanje_neuspesno</c>, <c>zahtev.otkazan</c> i greške repozitorijuma priloga.
    /// Kod neuspeha je vrednost <see cref="Guid.Empty"/>.
    /// </summary>
    public async Task<MaterialResult<Guid>> HandleAsync(
        AttachFileToMaterialCommand command,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        // Validacija pre čuvanja, da nevažeći zahtev ne ostavi sadržaj u skladištu.
        if (string.IsNullOrWhiteSpace(command.OriginalFileName))
            return Failure("prilog.validacija", "Izvorni naziv priloga je obavezan.");
        if (string.IsNullOrWhiteSpace(command.ContentType))
            return Failure("prilog.validacija", "Tip priloga je obavezan.");

        // US-05: tip i (kada je poznata unapred) veličina proveravaju se pre čuvanja.
        if (!_policy.IsAllowedFileName(command.OriginalFileName))
            return Rejected(AttachmentRejectionReason.UnsupportedType, command.OriginalFileName);
        if (command.Content.CanSeek &&
            !_policy.IsWithinMaxSize(command.Content.Length - command.Content.Position))
            return Rejected(AttachmentRejectionReason.TooLarge, command.OriginalFileName);

        var foundMaterial = await _materials.GetByIdAsync(command.MaterialId, cancellationToken);
        if (foundMaterial.IsFailure && foundMaterial.Error.Code != "materijal.nije_pronadjen")
            return Failure(foundMaterial.Error.Code, foundMaterial.Error.Message);

        if (foundMaterial.IsFailure)
            return Failure("materijal.nije_pronadjen", "Materijal ne postoji.");

        var material = foundMaterial.Value;

        // Veličina se meri na stvarno sačuvanim bajtovima, ne na deklarisanoj vrednosti.
        // Čim pročitani sadržaj pređe maksimum, brojač prestaje da predaje sadržaj (US-05).
        var counting = new ByteCountingStream(command.Content, _policy.MaxSizeInBytes);
        var saved = await _storage.SaveAsync(counting, cancellationToken);
        if (saved.IsFailure)
            return Failure(saved.Error.Code, saved.Error.Message);

        var storageKey = saved.Value;

        // Prevelika datoteka je skraćena pri čuvanju: sačuvani deo se briše i zapis se ne pravi.
        if (counting.LimitExceeded)
        {
            await DeleteStoredContentAsync(storageKey);
            return Rejected(AttachmentRejectionReason.TooLarge, command.OriginalFileName);
        }

        // Do ove tačke se dolazi samo ako je skladište potvrdilo čuvanje (vratilo ključ).
        var attachment = new MaterialAttachment(
            Guid.NewGuid(),
            material.Id,
            command.OriginalFileName,
            command.ContentType,
            counting.BytesRead,
            storageKey);

        var added = await _attachments.AddAsync(attachment, cancellationToken);
        if (added.IsFailure)
        {
            // Neuspela operacija ne sme delimično promeniti stanje (docs/architecture.md):
            // sadržaj bez zapisa priloga se uklanja, a vraća se izvorna greška upisa.
            await DeleteStoredContentAsync(storageKey);
            return Failure(added.Error.Code, added.Error.Message);
        }

        return MaterialResult<Guid>.Success(attachment.Id);
    }

    private static MaterialResult<Guid> Failure(string code, string message) =>
        MaterialResult<Guid>.Failure(code, message, Guid.Empty);

    private MaterialResult<Guid> Rejected(AttachmentRejectionReason reason, string fileName)
    {
        var code = reason == AttachmentRejectionReason.UnsupportedType
            ? "prilog.tip_nije_dozvoljen"
            : "prilog.prevelik";
        return Failure(code, _policy.DescribeRejection(reason, fileName.Trim()));
    }

    private async Task DeleteStoredContentAsync(string storageKey)
    {
        // Bez tokena otkazivanja: čišćenje mora da se izvrši i kada je zahtev otkazan.
        // Ishod brisanja se namerno ne prosleđuje: greška čišćenja ne sme da sakrije
        // izvornu grešku, a zaostali sadržaj nema zapis, pa ga korisnik ne vidi niti preuzima.
        _ = await _storage.DeleteAsync(storageKey, CancellationToken.None);
    }

    /// <summary>
    /// Omotač toka samo za čitanje koji broji pročitane bajtove. Čim broj pročitanih bajtova
    /// pređe dozvoljeni maksimum, postavlja <see cref="LimitExceeded"/> i dalje vraća kraj toka,
    /// pa skladište prestaje da čita, a handler odbija prilog.
    /// Izuzetak od pravila bez izuzetaka: .NET ugovor klase <see cref="Stream"/> za tok koji
    /// nije moguće pomerati ni upisivati (CanSeek/CanWrite = false) zahteva da Length, Position,
    /// Seek, SetLength i Write bacaju <see cref="NotSupportedException"/>. Te metode se ovde
    /// nikad ne pozivaju; postoje samo da bi tok ispravno zamenio <see cref="Stream"/>.
    /// </summary>
    private sealed class ByteCountingStream : Stream
    {
        private readonly Stream _inner;
        private readonly long _maxBytes;

        public ByteCountingStream(Stream inner, long maxBytes)
        {
            _inner = inner;
            _maxBytes = maxBytes;
        }

        public long BytesRead { get; private set; }

        public bool LimitExceeded { get; private set; }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (LimitExceeded)
                return 0;
            return Count(_inner.Read(buffer, offset, count));
        }

        public override async ValueTask<int> ReadAsync(
            Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (LimitExceeded)
                return 0;
            return Count(await _inner.ReadAsync(buffer, cancellationToken));
        }

        private int Count(int read)
        {
            BytesRead += read;
            if (BytesRead <= _maxBytes)
                return read;

            // Prekoračenje: ostatak se ne predaje skladištu, a handler odbija prilog.
            LimitExceeded = true;
            return 0;
        }

        public override Task<int> ReadAsync(
            byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}

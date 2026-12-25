namespace Application.Materials;

/// <summary>
/// Slučaj upotrebe: nastavnik otprema jednu ili više datoteka u materijal (ST-009, US-04).
/// Redosled:
/// 1. materijal mora postojati;
/// 2. korisnik mora pripadati nastavnom osoblju izvođenja materijala (ST-005, CONTRIBUTING.md);
/// 3. sve datoteke se proveravaju unapred (naziv, tip, prijavljena veličina, US-05),
///    pa ako je bilo koja neispravna, ne čuva se nijedna;
/// 4. datoteke se čuvaju redom preko <see cref="AttachFileToMaterialHandler"/> (US-06),
///    koji vezuje prilog tek posle uspešnog čuvanja i meri stvarnu veličinu.
/// Ishod ima dva nivoa:
/// - neuspeh celog zahteva (<c>materijal.nije_pronadjen</c>, <c>materijal.pristup_odbijen</c>,
///   <c>prilog.validacija</c>, <c>prilog.tip_nije_dozvoljen</c>, <c>prilog.prevelik</c>,
///   <c>zahtev.otkazan</c>); u koracima 1–3 tada se ne čuva nijedna datoteka;
/// - uspeh sa rezultatom po datoteci (US-06), redom kojim su poslate. Datoteka koja ne uspe
///   u koraku 4 prijavljuje se kao nesačuvana, prethodno sačuvane ostaju priložene, a
///   otpremanje se nastavlja sa sledećom datotekom.
/// </summary>
public sealed class UploadMaterialAttachmentsHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IMaterialAttachmentRepository _attachments;
    private readonly IOfferingStaffChecker _staffChecker;
    private readonly AttachmentUploadPolicy _policy;
    private readonly AttachFileToMaterialHandler _attachFile;

    public UploadMaterialAttachmentsHandler(
        IMaterialRepository materials,
        IMaterialAttachmentRepository attachments,
        IOfferingStaffChecker staffChecker,
        AttachmentUploadPolicy policy,
        AttachFileToMaterialHandler attachFile)
    {
        _materials = materials;
        _attachments = attachments;
        _staffChecker = staffChecker;
        _policy = policy;
        _attachFile = attachFile;
    }

    public async Task<MaterialResult<IReadOnlyList<AttachmentUploadResult>>> HandleAsync(
        UploadMaterialAttachmentsCommand command,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        var foundMaterial = await _materials.GetByIdAsync(command.MaterialId, cancellationToken);
        if (foundMaterial.IsFailure && foundMaterial.Error.Code != "materijal.nije_pronadjen")
            return Failure(foundMaterial.Error.Code, foundMaterial.Error.Message);

        if (foundMaterial.IsFailure)
            return Failure("materijal.nije_pronadjen", "Materijal ne postoji.");

        var material = foundMaterial.Value;

        var isStaff = command.RequestingUserId != Guid.Empty
            && await _staffChecker.IsStaffOnOfferingAsync(
                command.RequestingUserId,
                material.CourseOfferingId,
                cancellationToken);

        if (!isStaff)
        {
            return Failure(
                "materijal.pristup_odbijen",
                "Samo nastavno osoblje izvođenja može prilagati datoteke materijalu.");
        }

        if (command.Files is null || command.Files.Count == 0)
            return Failure("prilog.validacija", "Potrebno je poslati bar jednu datoteku.");

        foreach (var file in command.Files)
        {
            var valid = ValidateBeforeSaving(file);
            if (valid.IsFailure)
                return Failure(valid.Error.Code, valid.Error.Message);
        }

        var results = new List<AttachmentUploadResult>(command.Files.Count);
        foreach (var file in command.Files)
        {
            var saved = await SaveOneAsync(material.Id, file, cancellationToken);
            if (saved.IsFailure)
                return Failure(saved.Error.Code, saved.Error.Message);

            results.Add(saved.Value);
        }

        return MaterialResult<IReadOnlyList<AttachmentUploadResult>>.Success(results);
    }

    // US-06: ishod jedne datoteke ne utiče na ostale; svaka dobija sopstveni rezultat.
    // Neuspeh MaterialResult-a ovde znači samo otkazivanje celog zahteva. Datoteka koja nije
    // sačuvana je USPEŠAN MaterialResult koji nosi AttachmentUploadResult sa Saved = false.
    private async Task<MaterialResult<AttachmentUploadResult>> SaveOneAsync(
        Guid materialId,
        UploadedFile file,
        CancellationToken cancellationToken)
    {
        var name = file.FileName.Trim();

        if (cancellationToken.IsCancellationRequested)
            return Cancelled(name);

        var opened = OpenContent(file);
        if (opened.IsFailure)
            return FileOutcome(NotSaved(name));

        MaterialResult<Guid> attached;
        await using (var content = opened.Value)
        {
            attached = await _attachFile.HandleAsync(
                new AttachFileToMaterialCommand(materialId, file.FileName, file.ContentType, content),
                cancellationToken);
        }

        if (attached.IsFailure)
            return AttachFailureOutcome(name, attached.Error, cancellationToken);

        // Zapis je već upisan, pa se čita bez tokena otkazivanja: sačuvana datoteka
        // mora biti prijavljena kao sačuvana.
        var stored = await _attachments.GetByIdAsync(attached.Value, CancellationToken.None);
        if (stored.IsFailure)
            return FileOutcome(NotSaved(name));

        var attachment = stored.Value;
        return FileOutcome(AttachmentUploadResult.Success(new UploadedAttachment(
            attachment.Id, attachment.OriginalFileName, attachment.ContentType, attachment.SizeInBytes)));
    }

    // Granica prema ulazu (npr. multipart deo HTTP zahteva): otvaranje sadržaja prijavljuje
    // grešku izuzetkom (IOException ili UnauthorizedAccessException, isto kao u
    // LocalDiskAttachmentFileStorage), koji se ovde odmah pretvara u MaterialResult.
    // Tekst izuzetka se ne prikazuje korisniku.
    private static MaterialResult<Stream> OpenContent(UploadedFile file)
    {
        try
        {
            return MaterialResult<Stream>.Success(file.OpenReadStream());
        }
        catch (IOException)
        {
            return ContentUnavailable();
        }
        catch (UnauthorizedAccessException)
        {
            return ContentUnavailable();
        }
    }

    private static MaterialResult<Stream> ContentUnavailable() =>
        MaterialResult<Stream>.Failure(
            "prilog.cuvanje_neuspesno", "Sadržaj priloga nije dostupan.", Stream.Null);

    // Provera pre čuvanja bilo koje datoteke, da odbijena datoteka ne ostavi ostale delimično sačuvane.
    // Poruke prate format dokumentovan u ADR-0002.
    private MaterialResult<Unit> ValidateBeforeSaving(UploadedFile? file)
    {
        if (file is null)
            return Invalid("prilog.validacija", "Datoteka nije zadata.");
        if (string.IsNullOrWhiteSpace(file.FileName))
            return Invalid("prilog.validacija", "Izvorni naziv priloga je obavezan.");
        if (string.IsNullOrWhiteSpace(file.ContentType))
            return Invalid("prilog.validacija", $"Tip priloga '{file.FileName.Trim()}' je obavezan.");

        var name = file.FileName.Trim();

        if (!_policy.IsAllowedFileName(name))
        {
            return Invalid(
                "prilog.tip_nije_dozvoljen",
                $"Datoteka '{name}' nije priložena: tip datoteke nije dozvoljen. " +
                $"Dozvoljeni tipovi: {_policy.AllowedExtensionsDisplay}.");
        }

        if (!_policy.IsWithinMaxSize(file.Length))
        {
            return Invalid(
                "prilog.prevelik",
                $"Datoteka '{name}' nije priložena: veća je od dozvoljenih {_policy.MaxSizeDisplay}.");
        }

        return MaterialResult<Unit>.Success(new Unit());
    }

    private static MaterialResult<IReadOnlyList<AttachmentUploadResult>> Failure(string code, string message) =>
        MaterialResult<IReadOnlyList<AttachmentUploadResult>>.Failure(
            code, message, Array.Empty<AttachmentUploadResult>());

    private static MaterialResult<Unit> Invalid(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());

    // Greška AttachFileToMaterialHandler-a za jednu datoteku → rezultat te datoteke (US-06).
    // Isto ponašanje kao ranije sa izuzecima: otkazivanje prekida zahtev, odbijanje iz US-05
    // nosi svoju poruku, a ostale greške opštu poruku bez internih detalja.
    private static MaterialResult<AttachmentUploadResult> AttachFailureOutcome(
        string name, MaterialError error, CancellationToken cancellationToken) => error.Code switch
    {
        "zahtev.otkazan" when cancellationToken.IsCancellationRequested => Cancelled(name),
        "materijal.nije_pronadjen" => FileOutcome(AttachmentUploadResult.Failure(
            name, $"Datoteka '{name}' nije sačuvana: materijal više ne postoji.")),
        "prilog.prevelik" or "prilog.tip_nije_dozvoljen" => FileOutcome(
            AttachmentUploadResult.Failure(name, error.Message)),
        _ => FileOutcome(NotSaved(name))
    };

    private static MaterialResult<AttachmentUploadResult> FileOutcome(AttachmentUploadResult result) =>
        MaterialResult<AttachmentUploadResult>.Success(result);

    private static MaterialResult<AttachmentUploadResult> Cancelled(string name) =>
        MaterialResult<AttachmentUploadResult>.Failure(
            "zahtev.otkazan", "Zahtev je otkazan.", NotSaved(name));

    private static AttachmentUploadResult NotSaved(string name) =>
        AttachmentUploadResult.Failure(
            name, $"Datoteka '{name}' nije sačuvana: greška pri čuvanju. Pokušajte ponovo.");
}

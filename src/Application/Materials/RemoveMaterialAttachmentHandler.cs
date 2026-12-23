using System.Diagnostics.Contracts;

namespace Application.Materials;

/// <summary>
/// Zahtev za uklanjanje jednog priloga iz materijala (ST-009, US-07).
/// </summary>
public sealed class RemoveMaterialAttachmentCommand
{
    public RemoveMaterialAttachmentCommand(Guid requestingUserId, Guid materialId, Guid attachmentId)
    {
        RequestingUserId = requestingUserId;
        MaterialId = materialId;
        AttachmentId = attachmentId;
    }

    public Guid RequestingUserId { get; }
    public Guid MaterialId { get; }
    public Guid AttachmentId { get; }
}

/// <summary>
/// Slučaj upotrebe: nastavnik uklanja prilog iz materijala (ST-009, US-07, tačke 1 i 2).
/// Redosled: materijal mora postojati → korisnik mora pripadati nastavnom osoblju
/// izvođenja materijala (ST-005) → prilog mora postojati i pripadati tom materijalu →
/// uklanja se zapis priloga → briše se sadržaj datoteke iz skladišta.
/// Prilog se traži tek posle provere prava, pa korisnik bez prava ne može da sazna
/// koji prilozi postoje. Prilog drugog materijala se ne može ukloniti preko ovog materijala.
/// Zapis se uklanja pre datoteke: ako brisanje datoteke ne uspe, ostaje samo sadržaj bez
/// zapisa, koji niko ne vidi niti može da preuzme, a nikad zapis priloga bez datoteke
/// (poslovno pravilo ST-009).
/// Ishod je uspeh kada je prilog uklonjen, a inače neuspeh sa kodom <c>materijal.nije_pronadjen</c>,
/// <c>materijal.pristup_odbijen</c>, <c>prilog.nije_pronadjen</c>, <c>zahtev.otkazan</c>.
/// </summary>
public sealed class RemoveMaterialAttachmentHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IMaterialAttachmentRepository _attachments;
    private readonly IAttachmentFileStorage _storage;
    private readonly IOfferingStaffChecker _staffChecker;

    public RemoveMaterialAttachmentHandler(
        IMaterialRepository materials,
        IMaterialAttachmentRepository attachments,
        IAttachmentFileStorage storage,
        IOfferingStaffChecker staffChecker)
    {
        _materials = materials;
        _attachments = attachments;
        _storage = storage;
        _staffChecker = staffChecker;
    }

    public async Task<MaterialResult<Unit>> HandleAsync(
        RemoveMaterialAttachmentCommand command,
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
            return Failure("materijal.pristup_odbijen", "Samo nastavno osoblje izvođenja može uklanjati priloge materijala.");
        }

        var found = await _attachments.GetByIdAsync(command.AttachmentId, cancellationToken);
        if (found.IsFailure)
            return Failure(found.Error.Code, found.Error.Message);

        var attachment = found.Value;

        // Prilog drugog materijala se prijavljuje isto kao nepostojeći, da se ne otkrije da postoji.
        if (attachment.MaterialId != material.Id)
            return Failure("prilog.nije_pronadjen", "Prilog ne postoji.");

        // Istovremeni zahtev je mogao da ukloni isti prilog između čitanja i uklanjanja.
        var removed = await _attachments.RemoveAsync(attachment.Id, cancellationToken);
        if (removed.IsFailure)
            return removed;

        await TryDeleteStoredContentAsync(attachment.StorageKey);
        return MaterialResult<Unit>.Success(new Unit());
    }

    private static MaterialResult<Unit> Failure(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());

    private async Task TryDeleteStoredContentAsync(string storageKey)
    {
        // Bez tokena otkazivanja: zapis je već uklonjen, pa datoteka treba da se obriše
        // i kada je zahtev u međuvremenu otkazan.
        // Ishod brisanja se namerno ne prosleđuje: prilog je uklonjen iz materijala, a zaostali
        // sadržaj nema zapis, pa ga korisnik ne vidi niti može da preuzme. Greška brisanja
        // ne sme da poništi uspešno uklanjanje.
        _ = await _storage.DeleteAsync(storageKey, CancellationToken.None);
    }
}

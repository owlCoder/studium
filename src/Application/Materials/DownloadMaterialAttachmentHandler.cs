using Application.Access;
using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Zahtev za preuzimanje jednog priloga materijala (ST-009, zaštita pristupa, tačka 1).
/// </summary>
public sealed class DownloadMaterialAttachmentCommand
{
    public DownloadMaterialAttachmentCommand(
        Guid requestingUserId,
        Guid materialId,
        Guid attachmentId)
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
/// Preuzet prilog: zapis priloga i otvoren sadržaj datoteke; pozivalac zatvara tok.
/// Kod neuspeha rezultat nosi prazan prilog i <see cref="Stream.Null"/>.
/// </summary>
public sealed class DownloadedAttachment
{
    public DownloadedAttachment(
        MaterialAttachment attachment,
        Stream content)
    {
        Attachment = attachment;
        Content = content;
    }

    public MaterialAttachment Attachment { get; }
    public Stream Content { get; }
}

/// <summary>
/// Slučaj upotrebe: preuzimanje priloga materijala (ST-009, priča „Zaštita pristupa
/// materijalu i prilozima”, tačka 1: provera članstva pri svakom preuzimanju).
/// Prilog nema sopstvena prava: nasleđuje pravo materijala, a materijal pripada izvođenju.
/// Pravo ima korisnik koji je nastavno osoblje tog izvođenja (ST-005) ili aktivan student
/// tog izvođenja (ST-006). Provera se radi pri svakom pozivu, bez pamćenja ranijeg ishoda,
/// pa prekinuto članstvo odmah zatvara pristup.
/// Tačka 2: student preuzima samo iz objavljenog materijala. Za nacrt i povučen materijal
/// student dobija isti ishod kao za nepostojeći materijal (<c>materijal.nije_pronadjen</c>),
/// pa ni direktnom adresom ne saznaje da takav materijal postoji. Osoblje izvođenja
/// pristupa u svakom stanju.
/// Redosled: materijal mora postojati → pravo nad izvođenjem materijala → za studenta
/// materijal mora biti objavljen → prilog mora postojati i pripadati tom materijalu →
/// otvara se sadržaj. Prilog se traži tek posle provere prava, pa korisnik bez prava
/// ne može da sazna koji prilozi postoje.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005):
/// <c>zahtev.otkazan</c>, <c>materijal.nije_pronadjen</c>, <c>materijal.pristup_odbijen</c>,
/// <c>prilog.nije_pronadjen</c>, <c>prilog.sadrzaj_nedostaje</c> i <c>prilog.citanje_neuspesno</c>
/// (greške skladišta se prosleđuju).
/// </summary>
public sealed class DownloadMaterialAttachmentHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IMaterialAttachmentRepository _attachments;
    private readonly IAttachmentFileStorage _storage;
    private readonly IOfferingStaffChecker _staffChecker;
    private readonly IMembershipReader _memberships;

    public DownloadMaterialAttachmentHandler(
        IMaterialRepository materials,
        IMaterialAttachmentRepository attachments,
        IAttachmentFileStorage storage,
        IOfferingStaffChecker staffChecker,
        IMembershipReader memberships)
    {
        _materials = materials;
        _attachments = attachments;
        _storage = storage;
        _staffChecker = staffChecker;
        _memberships = memberships;
    }

    public async Task<MaterialResult<DownloadedAttachment>> HandleAsync(
        DownloadMaterialAttachmentCommand command,
        CancellationToken cancellationToken = default)
    {
        // Otkazivanje se proverava prvo, pre čitanja materijala i prava.
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        var foundMaterial = await _materials.GetByIdAsync(command.MaterialId, cancellationToken);
        if (foundMaterial.IsFailure && foundMaterial.Error.Code != "materijal.nije_pronadjen")
            return Failure(foundMaterial.Error.Code, foundMaterial.Error.Message);

        if (foundMaterial.IsFailure)
            return Failure("materijal.nije_pronadjen", "Materijal ne postoji.");

        var material = foundMaterial.Value;

        var access = await GetAccessAsync(command.RequestingUserId, material, cancellationToken);
        if (access == MaterialAccess.None)
        {
            return Failure(
                "materijal.pristup_odbijen",
                "Prilog mogu preuzeti samo nastavno osoblje i upisani studenti izvođenja materijala.");
        }

        // Tačka 2: nacrt i povučen materijal su za studenta kao da ne postoje.
        if (access == MaterialAccess.Student && !material.PublicationState.IsVisibleToStudents())
            return Failure("materijal.nije_pronadjen", "Materijal ne postoji.");

        var found = await _attachments.GetByIdAsync(command.AttachmentId, cancellationToken);
        if (found.IsFailure)
            return Failure(found.Error.Code, found.Error.Message);

        // Prilog drugog materijala se prijavljuje isto kao nepostojeći, da se ne otkrije da postoji.
        var attachment = found.Value;
        if (attachment.MaterialId != material.Id)
            return Failure("prilog.nije_pronadjen", "Prilog ne postoji.");

        var content = await _storage.OpenReadAsync(attachment.StorageKey, cancellationToken);
        if (content.IsFailure)
            return Failure(content.Error.Code, content.Error.Message);

        return MaterialResult<DownloadedAttachment>.Success(new(attachment, content.Value));
    }

    private static MaterialResult<DownloadedAttachment> Failure(string code, string message) =>
        MaterialResult<DownloadedAttachment>.Failure(code, message, new(new MaterialAttachment(), Stream.Null));

    private async Task<MaterialAccess> GetAccessAsync(
        Guid userId,
        Material material,
        CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
            return MaterialAccess.None;

        if (await _staffChecker.IsStaffOnOfferingAsync(userId, material.CourseOfferingId, cancellationToken))
            return MaterialAccess.Staff;

        return await _memberships.IsActiveStudentAsync(userId, material.CourseOfferingId, cancellationToken)
            ? MaterialAccess.Student
            : MaterialAccess.None;
    }

    /// <summary>
    /// Osnov po kom korisnik pristupa materijalu; osoblje ima prednost nad članstvom.
    /// </summary>
    private enum MaterialAccess
    {
        None,
        Staff,
        Student
    }
}

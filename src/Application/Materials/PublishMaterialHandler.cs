using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Zahtev za objavu materijala (ST-009, US-08).
/// </summary>
public sealed record PublishMaterialCommand(Guid RequestingUserId, Guid MaterialId);

/// <summary>
/// Slučaj upotrebe: nastavnik objavljuje materijal (ST-009, US-08).
/// Redosled: materijal mora postojati → korisnik mora pripadati nastavnom osoblju
/// izvođenja materijala (ST-005) → materijal mora biti nacrt ili povučen (US-09: ponovna
/// objava) → svaki prilog mora imati sačuvanu datoteku u skladištu (tačka 2) → stanje
/// postaje objavljen.
/// Stanje materijala i prilozi se otkrivaju tek posle provere prava.
/// Ako bilo kom prilogu nedostaje datoteka, objava se odbija i stanje se ne menja,
/// jer neispravan prenos ne sme ostaviti objavljen materijal sa nedostajućom datotekom
/// (poslovno pravilo ST-009, ADR-0001).
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005):
/// <c>materijal.nije_pronadjen</c>, <c>materijal.pristup_odbijen</c>, <c>materijal.nije_nacrt</c>
/// (materijal je već objavljen), <c>materijal.nedostaju_datoteke</c> (poruka navodi izvorne
/// nazive priloga bez datoteke) i greške repozitorijuma (npr. <c>zahtev.otkazan</c>).
/// </summary>
public sealed class PublishMaterialHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IMaterialAttachmentRepository _attachments;
    private readonly IAttachmentFileStorage _fileStorage;
    private readonly IOfferingStaffChecker _staffChecker;

    public PublishMaterialHandler(
        IMaterialRepository materials,
        IMaterialAttachmentRepository attachments,
        IAttachmentFileStorage fileStorage,
        IOfferingStaffChecker staffChecker)
    {
        _materials = materials;
        _attachments = attachments;
        _fileStorage = fileStorage;
        _staffChecker = staffChecker;
    }

    public async Task<MaterialResult<Unit>> HandleAsync(
        PublishMaterialCommand command,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        var material = await _materials.GetByIdAsync(command.MaterialId, cancellationToken);
        if (material is null)
            return Failure("materijal.nije_pronadjen", "Materijal nije pronađen.");

        var isStaff = command.RequestingUserId != Guid.Empty
            && await _staffChecker.IsStaffOnOfferingAsync(
                command.RequestingUserId,
                material.CourseOfferingId,
                cancellationToken);

        if (!isStaff)
            return Failure("materijal.pristup_odbijen", "Samo nastavno osoblje izvođenja može objaviti materijal.");

        // US-09: povučen materijal se može ponovo objaviti; odbija se samo već objavljen.
        if (material.PublicationState == MaterialPublicationState.Published)
            return Failure("materijal.nije_nacrt", "Objaviti se može samo nacrt ili povučen materijal.");

        var missing = await FindAttachmentsWithoutFileAsync(material.Id, cancellationToken);
        if (missing.Count > 0)
        {
            return Failure(
                "materijal.nedostaju_datoteke",
                $"Objava je odbijena jer nedostaju datoteke priloga: {string.Join(", ", missing)}.");
        }

        material.Publish();

        var saved = await _materials.UpdateAsync(material, cancellationToken);
        if (saved.IsFailure)
            return Failure(saved.Error.Code, saved.Error.Message);

        return MaterialResult<Unit>.Success(new Unit());
    }

    private async Task<IReadOnlyList<string>> FindAttachmentsWithoutFileAsync(
        Guid materialId,
        CancellationToken cancellationToken)
    {
        var attachments = await _attachments.ListByMaterialAsync(materialId, cancellationToken);
        var missing = new List<string>();

        foreach (var attachment in attachments)
        {
            // Postojanje se proverava otvaranjem za čitanje; sadržaj se odmah zatvara.
            await using var content = await _fileStorage.OpenReadAsync(attachment.StorageKey, cancellationToken);
            if (content is null)
                missing.Add(attachment.OriginalFileName);
        }

        return missing;
    }

    private static MaterialResult<Unit> Failure(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());
}

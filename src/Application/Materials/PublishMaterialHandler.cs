using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Zahtev za objavu materijala (ST-009, US-08).
/// </summary>
public sealed class PublishMaterialCommand
{
    public PublishMaterialCommand(Guid requestingUserId, Guid materialId)
    {
        RequestingUserId = requestingUserId;
        MaterialId = materialId;
    }

    public Guid RequestingUserId { get; }
    public Guid MaterialId { get; }
}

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
/// nazive priloga bez datoteke) i greške repozitorijuma i skladišta (npr. <c>zahtev.otkazan</c>,
/// <c>prilog.citanje_neuspesno</c>). Kao datoteka koja nedostaje računa se samo
/// <c>prilog.sadrzaj_nedostaje</c>; ostale greške skladišta zaustavljaju objavu i prosleđuju se.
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

        var foundMaterial = await _materials.GetByIdAsync(command.MaterialId, cancellationToken);
        if (foundMaterial.IsFailure && foundMaterial.Error.Code != "materijal.nije_pronadjen")
            return Failure(foundMaterial.Error.Code, foundMaterial.Error.Message);

        if (foundMaterial.IsFailure)
            return Failure("materijal.nije_pronadjen", "Materijal nije pronađen.");

        var material = foundMaterial.Value;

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

        var found = await FindAttachmentsWithoutFileAsync(material.Id, cancellationToken);
        if (found.IsFailure)
            return Failure(found.Error.Code, found.Error.Message);

        var missing = found.Value;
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

    private async Task<MaterialResult<IReadOnlyList<string>>> FindAttachmentsWithoutFileAsync(
        Guid materialId,
        CancellationToken cancellationToken)
    {
        var attachments = await _attachments.ListByMaterialAsync(materialId, cancellationToken);
        var missing = new List<string>();

        foreach (var attachment in attachments)
        {
            // Postojanje se proverava otvaranjem za čitanje; sadržaj se odmah zatvara
            // (kod neuspeha je to Stream.Null).
            var opened = await _fileStorage.OpenReadAsync(attachment.StorageKey, cancellationToken);
            await using var content = opened.Value;

            if (opened.IsSuccess)
                continue;

            if (opened.Error.Code != "prilog.sadrzaj_nedostaje")
            {
                return MaterialResult<IReadOnlyList<string>>.Failure(
                    opened.Error.Code, opened.Error.Message, Array.Empty<string>());
            }

            missing.Add(attachment.OriginalFileName);
        }

        return MaterialResult<IReadOnlyList<string>>.Success(missing);
    }

    private static MaterialResult<Unit> Failure(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());
}

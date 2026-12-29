using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Premešta materijal u drugu fasciklu ili u koren izvođenja (ST-010, US-06).
/// Menja se samo fascikla materijala: identifikator, stanje objave, prilozi i spoljne veze
/// ostaju isti (poslovno pravilo ST-010: premeštanje ne menja identifikator materijala).
/// Redosled provera: otkazan zahtev, zatim materijal mora postojati, zatim pravo pristupa
/// (korisnik mora pripadati nastavnom osoblju izvođenja materijala, ST-005), zatim odredišna
/// fascikla mora postojati (osim za koren) i pripadati istom izvođenju kao materijal, pa upis.
/// Odbijen zahtev ne menja skladište.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005):
/// <c>zahtev.otkazan</c>, <c>materijal.nije_pronadjen</c>, <c>materijal.pristup_odbijen</c>,
/// <c>fascikla.nije_pronadjena</c> (i za fasciklu drugog izvođenja) i greške repozitorijuma.
/// </summary>
public sealed class MoveMaterialToFolderHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IMaterialFolderRepository _folders;
    private readonly IOfferingStaffChecker _staffChecker;

    public MoveMaterialToFolderHandler(
        IMaterialRepository materials,
        IMaterialFolderRepository folders,
        IOfferingStaffChecker staffChecker)
    {
        _materials = materials;
        _folders = folders;
        _staffChecker = staffChecker;
    }

    public async Task<MaterialResult<Unit>> HandleAsync(
        MoveMaterialToFolderCommand command,
        CancellationToken cancellationToken = default)
    {
        // Provera osoblja za otkazan zahtev vraća false, pa se otkazivanje proverava pre nje;
        // inače bi se prijavilo kao odbijen pristup (isto kao RenameMaterialFolderHandler).
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        // Izvođenje se čita iz materijala, pa se pravo proverava nad izvođenjem kome on stvarno pripada.
        var found = await _materials.GetByIdAsync(command.MaterialId, cancellationToken);
        if (found.IsFailure)
            return Failure(found.Error.Code, found.Error.Message);

        var material = found.Value;

        var isStaff = command.RequestingUserId != Guid.Empty
            && await _staffChecker.IsStaffOnOfferingAsync(
                command.RequestingUserId,
                material.CourseOfferingId,
                cancellationToken);

        if (!isStaff)
            return Failure("materijal.pristup_odbijen", "Samo nastavno osoblje izvođenja može premestiti materijal.");

        // Koren izvođenja uvek postoji; fascikla se traži samo kad je zadata.
        if (command.TargetFolderId != MaterialFolder.RootId)
        {
            var target = await _folders.GetByIdAsync(command.TargetFolderId, cancellationToken);
            if (target.IsFailure && target.Error.Code != "fascikla.nije_pronadjena")
                return Failure(target.Error.Code, target.Error.Message);

            // Fascikla drugog izvođenja se odbija, inače bi materijal otišao u strukturu drugog
            // predmeta. Greška je ista kao za nepostojeću fasciklu, da odgovor ne otkriva da
            // fascikla postoji na drugom izvođenju (isto kao CreateMaterialFolderHandler, US-02).
            if (target.IsFailure || target.Value.CourseOfferingId != material.CourseOfferingId)
                return Failure("fascikla.nije_pronadjena", "Odredišna fascikla ne postoji.");
        }

        material.MoveToFolder(command.TargetFolderId);

        var saved = await _materials.UpdateAsync(material, cancellationToken);
        if (saved.IsFailure)
            return Failure(saved.Error.Code, saved.Error.Message);

        return MaterialResult<Unit>.Success(new Unit());
    }

    private static MaterialResult<Unit> Failure(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());
}

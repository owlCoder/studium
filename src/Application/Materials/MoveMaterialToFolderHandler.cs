namespace Application.Materials;

/// <summary>
/// Premešta materijal u drugu fasciklu ili u koren izvođenja (ST-010, US-06).
/// Menja se samo fascikla materijala (i mesto: poslednje na novom nivou, US-09): identifikator, stanje objave, prilozi i spoljne veze
/// ostaju isti (poslovno pravilo ST-010: premeštanje ne menja identifikator materijala).
/// Redosled provera: otkazan zahtev, zatim materijal mora postojati, zatim pravo pristupa
/// (korisnik mora pripadati nastavnom osoblju izvođenja materijala, ST-005), pa premeštanje.
/// Odredište (postoji i pripada istom izvođenju kao materijal) proverava repozitorijum, nedeljivo sa izmenom.
/// Odbijen zahtev ne menja skladište.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005):
/// <c>zahtev.otkazan</c>, <c>materijal.nije_pronadjen</c>, <c>materijal.pristup_odbijen</c>,
/// <c>fascikla.nije_pronadjena</c> (i za fasciklu drugog izvođenja) i greške repozitorijuma.
/// </summary>
public sealed class MoveMaterialToFolderHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IOfferingStaffChecker _staffChecker;

    public MoveMaterialToFolderHandler(
        IMaterialRepository materials,
        IOfferingStaffChecker staffChecker)
    {
        _materials = materials;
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

        return await _materials.MoveAsync(material, command.TargetFolderId, cancellationToken);
    }

    private static MaterialResult<Unit> Failure(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());
}

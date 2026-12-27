namespace Application.Materials;

/// <summary>
/// Uklanja praznu fasciklu (ST-010, US-10). Neprazna se odbija (poslovno pravilo ST-010:
/// uklanjanje neprazne fascikle zahteva prethodno premeštanje sadržaja).
/// Redosled provera: otkazan zahtev, zatim fascikla mora postojati, zatim pravo pristupa
/// (korisnik mora pripadati nastavnom osoblju izvođenja fascikle, ST-005), zatim u fascikli ne sme
/// biti materijala ni u jednom stanju objave, pa uklanjanje. Podfascikle proverava repozitorijum
/// nedeljivo sa uklanjanjem. Odbijen zahtev ne menja skladište.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005):
/// <c>zahtev.otkazan</c>, <c>fascikla.nije_pronadjena</c>, <c>fascikla.pristup_odbijen</c>,
/// <c>fascikla.nije_prazna</c> i greške repozitorijuma.
/// </summary>
public sealed class RemoveMaterialFolderHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IMaterialFolderRepository _folders;
    private readonly IOfferingStaffChecker _staffChecker;

    public RemoveMaterialFolderHandler(
        IMaterialRepository materials,
        IMaterialFolderRepository folders,
        IOfferingStaffChecker staffChecker)
    {
        _materials = materials;
        _folders = folders;
        _staffChecker = staffChecker;
    }

    public async Task<MaterialResult<Unit>> HandleAsync(
        RemoveMaterialFolderCommand command,
        CancellationToken cancellationToken = default)
    {
        // Provera osoblja za otkazan zahtev vraća false, pa se otkazivanje proverava pre nje;
        // inače bi se prijavilo kao odbijen pristup (isto kao RenameMaterialFolderHandler).
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        // Izvođenje se čita iz fascikle, pa se pravo proverava nad izvođenjem kome ona stvarno pripada.
        var found = await _folders.GetByIdAsync(command.FolderId, cancellationToken);
        if (found.IsFailure)
            return Failure(found.Error.Code, found.Error.Message);

        var folder = found.Value;

        var isStaff = command.RequestingUserId != Guid.Empty
            && await _staffChecker.IsStaffOnOfferingAsync(
                command.RequestingUserId,
                folder.CourseOfferingId,
                cancellationToken);

        if (!isStaff)
            return Failure("fascikla.pristup_odbijen", "Samo nastavno osoblje izvođenja može ukloniti fasciklu.");

        // Sadržaj se proverava tek posle prava, da neovlašćen korisnik ne sazna da li ga fascikla ima.
        // Materijal je uvek na istom izvođenju kao njegova fascikla (US-05, US-06).
        var materials = await _materials.ListByOfferingAsync(folder.CourseOfferingId, cancellationToken);
        if (materials.IsFailure)
            return Failure(materials.Error.Code, materials.Error.Message);

        if (materials.Value.Any(m => m.FolderId == folder.Id))
            return Failure("fascikla.nije_prazna", "Fascikla nije prazna. Prvo premestite njen sadržaj.");

        // Repozitorijum odbija fasciklu sa podfasciklama i fasciklu koju je istovremeni zahtev već uklonio.
        return await _folders.RemoveAsync(folder.Id, cancellationToken);
    }

    private static MaterialResult<Unit> Failure(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());
}

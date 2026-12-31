namespace Application.Materials;

/// <summary>
/// Premešta fasciklu u drugu fasciklu ili u koren izvođenja (ST-010, US-08).
/// Menja se samo nadređena fascikla i mesto na nivou; podfascikle i materijali ostaju vezani
/// za fasciklu, pa idu zajedno sa njom.
/// Redosled provera: otkazan zahtev, zatim fascikla mora postojati, zatim pravo pristupa
/// (korisnik mora pripadati nastavnom osoblju izvođenja fascikle, ST-005), pa premeštanje.
/// Odredište, ciklus i naziv proverava repozitorijum, nedeljivo sa izmenom.
/// Odbijen zahtev ne menja skladište.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005):
/// <c>zahtev.otkazan</c>, <c>fascikla.nije_pronadjena</c>, <c>fascikla.pristup_odbijen</c>,
/// <c>fascikla.ciklus</c>, <c>fascikla.naziv_zauzet</c>.
/// </summary>
public sealed class MoveMaterialFolderHandler
{
    private readonly IMaterialFolderRepository _folders;
    private readonly IOfferingStaffChecker _staffChecker;

    public MoveMaterialFolderHandler(IMaterialFolderRepository folders, IOfferingStaffChecker staffChecker)
    {
        _folders = folders;
        _staffChecker = staffChecker;
    }

    public async Task<MaterialResult<Unit>> HandleAsync(
        MoveMaterialFolderCommand command,
        CancellationToken cancellationToken = default)
    {
        // Otkazan zahtev se proverava prvi, da se ne prijavi kao odbijen pristup.
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        var found = await _folders.GetByIdAsync(command.FolderId, cancellationToken);
        if (found.IsFailure)
            return Failure(found.Error.Code, found.Error.Message);

        var isStaff = command.RequestingUserId != Guid.Empty
            && await _staffChecker.IsStaffOnOfferingAsync(
                command.RequestingUserId,
                found.Value.CourseOfferingId,
                cancellationToken);

        if (!isStaff)
            return Failure("fascikla.pristup_odbijen", "Samo nastavno osoblje izvođenja može premestiti fasciklu.");

        return await _folders.MoveAsync(found.Value.Id, command.TargetFolderId, cancellationToken);
    }

    private static MaterialResult<Unit> Failure(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());
}

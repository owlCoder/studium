namespace Application.Materials;

/// <summary>
/// Uklanja fasciklu (ST-010, US-10, tačka 1).
/// Redosled provera: otkazan zahtev, zatim fascikla mora postojati, zatim pravo pristupa
/// (korisnik mora pripadati nastavnom osoblju izvođenja fascikle, ST-005), pa uklanjanje.
/// Odbijen zahtev ne menja skladište.
/// Još se ne proverava da li je fascikla prazna: odbijanje neprazne fascikle je US-10, tačka 2,
/// i mora biti urađeno pre spajanja u timsku granu.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005):
/// <c>zahtev.otkazan</c>, <c>fascikla.nije_pronadjena</c>, <c>fascikla.pristup_odbijen</c>
/// i greške repozitorijuma.
/// </summary>
public sealed class RemoveMaterialFolderHandler
{
    private readonly IMaterialFolderRepository _repository;
    private readonly IOfferingStaffChecker _staffChecker;

    public RemoveMaterialFolderHandler(IMaterialFolderRepository repository, IOfferingStaffChecker staffChecker)
    {
        _repository = repository;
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
        var found = await _repository.GetByIdAsync(command.FolderId, cancellationToken);
        if (found.IsFailure)
            return Failure(found.Error.Code, found.Error.Message);

        var isStaff = command.RequestingUserId != Guid.Empty
            && await _staffChecker.IsStaffOnOfferingAsync(
                command.RequestingUserId,
                found.Value.CourseOfferingId,
                cancellationToken);

        if (!isStaff)
            return Failure("fascikla.pristup_odbijen", "Samo nastavno osoblje izvođenja može ukloniti fasciklu.");

        // Istovremeni zahtev je mogao da ukloni istu fasciklu između čitanja i uklanjanja;
        // tada repozitorijum vraća grešku, koja se prosleđuje.
        return await _repository.RemoveAsync(found.Value.Id, cancellationToken);
    }

    private static MaterialResult<Unit> Failure(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());
}

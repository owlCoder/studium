using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Preimenuje fasciklu (ST-010, preimenovanje foldera). Menja se samo naziv: identifikator, nadređena fascikla
/// i redosled ostaju isti, pa podfascikle i materijali koji upućuju na fasciklu ostaju ispravno
/// vezani.
/// Redosled provera: otkazan zahtev, zatim fascikla mora postojati, zatim pravo pristupa
/// (korisnik mora pripadati nastavnom osoblju izvođenja fascikle, ST-005), zatim naziv
/// (isto pravilo kao pri kreiranju, <see cref="MaterialFolderNameRules"/>), pa izmena.
/// Zauzetost naziva na nivou proverava repozitorijum nedeljivo sa izmenom. Odbijen zahtev ne
/// menja skladište.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005):
/// <c>zahtev.otkazan</c>, <c>fascikla.nije_pronadjena</c>, <c>fascikla.pristup_odbijen</c>,
/// <c>fascikla.validacija</c>, <c>fascikla.naziv_zauzet</c> i greške repozitorijuma.
/// </summary>
public sealed class RenameMaterialFolderHandler
{
    private readonly IMaterialFolderRepository _repository;
    private readonly IOfferingStaffChecker _staffChecker;

    public RenameMaterialFolderHandler(IMaterialFolderRepository repository, IOfferingStaffChecker staffChecker)
    {
        _repository = repository;
        _staffChecker = staffChecker;
    }

    public async Task<MaterialResult<MaterialFolder>> HandleAsync(
        RenameMaterialFolderCommand command,
        CancellationToken cancellationToken = default)
    {
        // Provera osoblja za otkazan zahtev vraća false, pa se otkazivanje proverava pre nje;
        // inače bi se prijavilo kao odbijen pristup (isto kao CreateMaterialFolderHandler).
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
            return Failure("fascikla.pristup_odbijen", "Samo nastavno osoblje izvođenja može preimenovati fasciklu.");

        var validName = MaterialFolderNameRules.Validate(command.NewName);
        if (validName.IsFailure)
            return Failure(validName.Error.Code, validName.Error.Message);

        var renamed = await _repository.RenameAsync(found.Value.Id, command.NewName, cancellationToken);
        if (renamed.IsFailure)
            return Failure(renamed.Error.Code, renamed.Error.Message);

        return renamed;
    }

    private static MaterialResult<MaterialFolder> Failure(string code, string message) =>
        MaterialResult<MaterialFolder>.Failure(code, message, new MaterialFolder());
}

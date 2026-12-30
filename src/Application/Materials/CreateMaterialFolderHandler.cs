using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Kreira fasciklu na izvođenju predmeta i postavlja je na kraj nivoa: u korenu (ST-010, US-01)
/// ili u zadatoj nadređenoj fascikli (US-02).
/// Redosled provera: otkazan zahtev, zatim pravo pristupa (korisnik mora pripadati nastavnom
/// osoblju tog izvođenja, ST-005), zatim obavezan naziv (<see cref="MaterialFolderNameRules"/>),
/// zatim nadređena fascikla (ako je zadata, mora pripadati istom izvođenju),
/// zatim da li je naziv slobodan na tom nivou, pa upis.
/// Odbijen zahtev ne menja skladište.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005):
/// <c>zahtev.otkazan</c>, <c>fascikla.pristup_odbijen</c>, <c>fascikla.validacija</c>,
/// <c>fascikla.nije_pronadjena</c>, <c>fascikla.naziv_zauzet</c> i greške repozitorijuma.
/// </summary>
public sealed class CreateMaterialFolderHandler
{
    private readonly IMaterialFolderRepository _repository;
    private readonly IOfferingStaffChecker _staffChecker;

    public CreateMaterialFolderHandler(IMaterialFolderRepository repository, IOfferingStaffChecker staffChecker)
    {
        _repository = repository;
        _staffChecker = staffChecker;
    }

    public async Task<MaterialResult<MaterialFolder>> HandleAsync(
        CreateMaterialFolderCommand command,
        CancellationToken cancellationToken = default)
    {
        // Provera osoblja za otkazan zahtev vraća false, pa se otkazivanje proverava pre nje;
        // inače bi se prijavilo kao odbijen pristup (isto kao CreateMaterialHandler).
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        var isStaff = command.RequestingUserId != Guid.Empty
            && command.CourseOfferingId != Guid.Empty
            && await _staffChecker.IsStaffOnOfferingAsync(
                command.RequestingUserId,
                command.CourseOfferingId,
                cancellationToken);

        if (!isStaff)
            return Failure("fascikla.pristup_odbijen", "Samo nastavno osoblje izvođenja može kreirati fasciklu.");

        var nameCheck = MaterialFolderNameRules.Validate(command.Name);
        if (nameCheck.IsFailure)
            return Failure(nameCheck.Error.Code, nameCheck.Error.Message);

        // Koren izvođenja uvek postoji; nadređena fascikla se traži samo kad je zadata.
        if (command.ParentFolderId != MaterialFolder.RootId)
        {
            var parent = await _repository.GetByIdAsync(command.ParentFolderId, cancellationToken);
            if (parent.IsFailure && parent.Error.Code != "fascikla.nije_pronadjena")
                return Failure(parent.Error.Code, parent.Error.Message);

            // Ista greška za nepostojeću fasciklu i fasciklu drugog izvođenja, da odgovor
            // ne otkriva da fascikla postoji na drugom izvođenju.
            if (parent.IsFailure || parent.Value.CourseOfferingId != command.CourseOfferingId)
                return Failure(MaterialFolderErrors.ParentNotFoundCode, MaterialFolderErrors.ParentNotFoundMessage);
        }

        var siblings = await _repository.ListByParentAsync(
            command.CourseOfferingId,
            command.ParentFolderId,
            cancellationToken);
        if (siblings.IsFailure)
            return Failure(siblings.Error.Code, siblings.Error.Message);

        if (siblings.Value.Any(f => f.HasName(command.Name)))
            return Failure("fascikla.naziv_zauzet", "Fascikla sa tim nazivom već postoji na ovom nivou.");

        var folder = new MaterialFolder(
            Guid.NewGuid(),
            command.CourseOfferingId,
            command.ParentFolderId,
            command.Name,
            NextSortOrder(siblings.Value));

        var added = await _repository.AddAsync(folder, cancellationToken);
        if (added.IsFailure)
            return Failure(added.Error.Code, added.Error.Message);

        return MaterialResult<MaterialFolder>.Success(folder);
    }

    // Najveći + 1, a ne broj fascikli: posle uklanjanja fascikle broj može biti već zauzet.
    private static int NextSortOrder(IReadOnlyList<MaterialFolder> siblings) =>
        siblings.Count == 0 ? 0 : siblings.Max(f => f.SortOrder) + 1;

    private static MaterialResult<MaterialFolder> Failure(string code, string message) =>
        MaterialResult<MaterialFolder>.Failure(code, message, new MaterialFolder());
}

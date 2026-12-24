namespace Application.Materials;

/// <summary>Zahtev nastavnika za strukturu fascikli i materijala jednog izvođenja (ST-010, US-04).</summary>
public sealed class GetMaterialStructureForStaffQuery
{
    public GetMaterialStructureForStaffQuery(Guid requestingUserId, Guid courseOfferingId)
    {
        RequestingUserId = requestingUserId;
        CourseOfferingId = courseOfferingId;
    }

    public Guid RequestingUserId { get; }
    public Guid CourseOfferingId { get; }
}

/// <summary>
/// Slučaj upotrebe: nastavnik vidi celu strukturu fascikli i materijala svog izvođenja (ST-010, US-04).
/// Redosled: zahtev nije otkazan → korisnik mora pripadati nastavnom osoblju izvođenja
/// (ST-005, <see cref="IOfferingStaffChecker"/>) → čitaju se materijali i fascikle → sastavlja se stablo.
/// Podaci se čitaju tek posle provere prava, pa korisnik bez prava ne saznaje ni nazive fascikli.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005).
/// </summary>
public sealed class GetMaterialStructureForStaffHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IMaterialFolderRepository _folders;
    private readonly IOfferingStaffChecker _staffChecker;

    public GetMaterialStructureForStaffHandler(
        IMaterialRepository materials,
        IMaterialFolderRepository folders,
        IOfferingStaffChecker staffChecker)
    {
        _materials = materials;
        _folders = folders;
        _staffChecker = staffChecker;
    }

    /// <summary>
    /// Vraća koren stabla; prazan koren kod uspeha znači da izvođenje nema ni fascikli ni materijala.
    /// Neuspeh (vrednost je prazan koren): <c>zahtev.otkazan</c>, <c>fascikla.pristup_odbijen</c>,
    /// <c>struktura.neispravna</c> ili greška skladišta.
    /// </summary>
    public async Task<MaterialResult<MaterialFolderNode>> HandleAsync(
        GetMaterialStructureForStaffQuery query,
        CancellationToken cancellationToken = default)
    {
        // Otkazan zahtev se proverava prvi, da se ne prijavi kao odbijen pristup.
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        var isStaff = query.RequestingUserId != Guid.Empty
            && query.CourseOfferingId != Guid.Empty
            && await _staffChecker.IsStaffOnOfferingAsync(
                query.RequestingUserId,
                query.CourseOfferingId,
                cancellationToken);

        if (!isStaff)
        {
            return Failure(
                "fascikla.pristup_odbijen",
                "Strukturu materijala vidi samo nastavno osoblje izvođenja.");
        }

        var materials = await _materials.ListByOfferingAsync(query.CourseOfferingId, cancellationToken);
        if (materials.IsFailure)
            return Failure(materials.Error.Code, materials.Error.Message);

        var folders = await _folders.ListByOfferingAsync(query.CourseOfferingId, cancellationToken);
        if (folders.IsFailure)
            return Failure(folders.Error.Code, folders.Error.Message);

        return MaterialStructureTree.Build(folders.Value, materials.Value);
    }

    private static MaterialResult<MaterialFolderNode> Failure(string code, string message) =>
        MaterialResult<MaterialFolderNode>.Failure(code, message, MaterialFolderNode.Empty);
}

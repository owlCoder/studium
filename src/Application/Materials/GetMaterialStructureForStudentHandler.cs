using Application.Access;
using Domain.Materials;

namespace Application.Materials;

/// <summary>Zahtev studenta za strukturu fascikli i materijala jednog izvođenja (ST-010, struktura za studenta).</summary>
public sealed class GetMaterialStructureForStudentQuery
{
    public GetMaterialStructureForStudentQuery(Guid requestingUserId, Guid courseOfferingId)
    {
        RequestingUserId = requestingUserId;
        CourseOfferingId = courseOfferingId;
    }

    public Guid RequestingUserId { get; }
    public Guid CourseOfferingId { get; }
}

/// <summary>
/// Slučaj upotrebe: student vidi istu strukturu fascikli kao nastavnik, za izvođenje na koje je upisan
/// (ST-010, struktura za studenta).
/// Pravo ima samo aktivan student izvođenja (ST-006, <see cref="IMembershipReader.IsActiveStudentAsync"/>),
/// isto pravilo kao kod liste materijala za studenta (ST-009).
/// Redosled: zahtev nije otkazan → provera prava → čitaju se materijali i fascikle → zadržavaju se
/// samo materijali vidljivi studentima (<see cref="MaterialVisibility.IsVisibleToStudents"/>) → sastavlja se stablo.
/// Podaci se čitaju tek posle provere prava, pa korisnik bez prava ne saznaje ni nazive fascikli.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005).
/// </summary>
public sealed class GetMaterialStructureForStudentHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IMaterialFolderRepository _folders;
    private readonly IMembershipReader _memberships;

    public GetMaterialStructureForStudentHandler(
        IMaterialRepository materials,
        IMaterialFolderRepository folders,
        IMembershipReader memberships)
    {
        _materials = materials;
        _folders = folders;
        _memberships = memberships;
    }

    /// <summary>
    /// Vraća koren stabla; prazan koren kod uspeha znači da nema ni fascikli ni dostupnih materijala.
    /// Neuspeh (vrednost je prazan koren): <c>zahtev.otkazan</c>, <c>fascikla.pristup_odbijen</c>
    /// (korisnik ili izvođenje nisu zadati, ili korisnik nije aktivan student izvođenja),
    /// <c>struktura.neispravna</c> ili greška skladišta.
    /// </summary>
    public async Task<MaterialResult<MaterialFolderNode>> HandleAsync(
        GetMaterialStructureForStudentQuery query,
        CancellationToken cancellationToken = default)
    {
        // Otkazan zahtev se proverava prvi, da se ne prijavi kao odbijen pristup.
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        var isActiveStudent = query.RequestingUserId != Guid.Empty
            && query.CourseOfferingId != Guid.Empty
            && await _memberships.IsActiveStudentAsync(
                query.RequestingUserId,
                query.CourseOfferingId,
                cancellationToken);

        if (!isActiveStudent)
        {
            return Failure(
                "fascikla.pristup_odbijen",
                "Strukturu materijala vide samo studenti upisani na izvođenje predmeta.");
        }

        var materials = await _materials.ListByOfferingAsync(query.CourseOfferingId, cancellationToken);
        if (materials.IsFailure)
            return Failure(materials.Error.Code, materials.Error.Message);

        var folders = await _folders.ListByOfferingAsync(query.CourseOfferingId, cancellationToken);
        if (folders.IsFailure)
            return Failure(folders.Error.Code, folders.Error.Message);

        // Nacrt i povučen materijal ne ulaze u stablo, pa student ne saznaje ni njihov naziv.
        var visible = materials.Value
            .Where(m => m.PublicationState.IsVisibleToStudents())
            .ToArray();

        return MaterialStructureTree.Build(folders.Value, visible);
    }

    private static MaterialResult<MaterialFolderNode> Failure(string code, string message) =>
        MaterialResult<MaterialFolderNode>.Failure(code, message, MaterialFolderNode.Empty);
}

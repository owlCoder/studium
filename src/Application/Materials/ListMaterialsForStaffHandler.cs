using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Zahtev nastavnika za listu materijala jednog izvođenja predmeta (ST-009, US-08, tačka 3).
/// </summary>
public sealed record ListMaterialsForStaffQuery(
    Guid RequestingUserId,
    Guid CourseOfferingId);

/// <summary>
/// Jedna stavka liste materijala koju vidi nastavnik: identifikator, naziv i stanje objave.
/// </summary>
public sealed record StaffMaterialListItem(
    Guid Id,
    string Name,
    MaterialPublicationState PublicationState);

/// <summary>
/// Slučaj upotrebe: nastavnik vidi sve materijale svog izvođenja sa stanjem objave
/// (ST-009, US-08, tačka 3), da bi mogao da objavi nacrt ili ponovo objavi povučen materijal (US-09).
/// Pravo ima samo nastavno osoblje izvođenja (ST-005, <see cref="IOfferingStaffChecker"/>).
/// Redosled: zahtev nije otkazan → korisnik mora pripadati nastavnom osoblju izvođenja →
/// čitaju se materijali izvođenja.
/// Materijali se čitaju tek posle provere prava, pa korisnik bez prava ne saznaje ni da nacrti postoje.
/// Vraćaju se materijali u svim stanjima (nacrt, objavljen, povučen), uređeni po nazivu.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005).
/// </summary>
public sealed class ListMaterialsForStaffHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IOfferingStaffChecker _staffChecker;

    public ListMaterialsForStaffHandler(
        IMaterialRepository materials,
        IOfferingStaffChecker staffChecker)
    {
        _materials = materials;
        _staffChecker = staffChecker;
    }

    /// <summary>
    /// Vraća materijale izvođenja u svim stanjima; prazna lista znači da izvođenje nema materijala.
    /// Neuspeh (vrednost je prazna lista): <c>zahtev.otkazan</c> (proverava se pre svega ostalog),
    /// <c>materijal.pristup_odbijen</c> (korisnik ili izvođenje nisu zadati, ili korisnik nije
    /// nastavno osoblje izvođenja).
    /// </summary>
    public async Task<MaterialResult<IReadOnlyList<StaffMaterialListItem>>> HandleAsync(
        ListMaterialsForStaffQuery query,
        CancellationToken cancellationToken = default)
    {
        // Otkazan zahtev se proverava prvi, da se ne prijavi kao odbijen pristup (isto kao US-10).
        // ListByOfferingAsync zadržava potpis i ne prijavljuje otkazivanje (dogovor US-08 i US-10,
        // isto kao ListByMaterialAsync u ADR-0005), pa otkazivanje proverava handler.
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
                "materijal.pristup_odbijen",
                "Listu materijala sa stanjem objave vidi samo nastavno osoblje izvođenja.");
        }

        var materials = await _materials.ListByOfferingAsync(query.CourseOfferingId, cancellationToken);

        IReadOnlyList<StaffMaterialListItem> items = materials
            .Where(m => m.CourseOfferingId == query.CourseOfferingId)
            .OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(m => m.Id)
            .Select(m => new StaffMaterialListItem(m.Id, m.Name, m.PublicationState))
            .ToArray();

        return MaterialResult<IReadOnlyList<StaffMaterialListItem>>.Success(items);
    }

    private static MaterialResult<IReadOnlyList<StaffMaterialListItem>> Failure(string code, string message) =>
        MaterialResult<IReadOnlyList<StaffMaterialListItem>>.Failure(
            code,
            message,
            Array.Empty<StaffMaterialListItem>());
}

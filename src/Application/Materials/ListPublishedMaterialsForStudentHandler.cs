using Application.Access;
using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Zahtev studenta za listu materijala jednog izvođenja predmeta (ST-009, US-10).
/// </summary>
public sealed class ListPublishedMaterialsForStudentQuery
{
    public ListPublishedMaterialsForStudentQuery(Guid requestingUserId, Guid courseOfferingId)
    {
        RequestingUserId = requestingUserId;
        CourseOfferingId = courseOfferingId;
    }

    public Guid RequestingUserId { get; }
    public Guid CourseOfferingId { get; }
}

/// <summary>
/// Jedna stavka liste materijala koju vidi student: identifikator, naziv i opis.
/// </summary>
public sealed class StudentMaterialListItem
{
    public StudentMaterialListItem(Guid id, string name, string description)
    {
        Id = id;
        Name = name;
        Description = description;
    }

    public Guid Id { get; }
    public string Name { get; }
    public string Description { get; }
}

/// <summary>
/// Slučaj upotrebe: student vidi listu objavljenih materijala izvođenja predmeta
/// na koje je upisan (ST-009, US-10, tačka 1).
/// Pravo ima samo aktivan student izvođenja (ST-006, <see cref="IMembershipReader.IsActiveStudentAsync"/>),
/// isto pravilo kao kod detalja materijala (US-11).
/// Redosled: korisnik mora biti aktivan student izvođenja → čitaju se materijali izvođenja →
/// zadržavaju se samo materijali vidljivi studentima (<see cref="MaterialVisibility.IsVisibleToStudents"/>,
/// zajedničko pravilo sa zaštitom pristupa i US-11: nacrt i povučen materijal se ne vraćaju).
/// Materijali se čitaju tek posle provere prava, pa korisnik bez prava ne saznaje šta postoji.
/// Lista je uređena po nazivu da bi odgovor bio stabilan.
/// Prazna lista znači da student nema dostupnih materijala; stranica je prikazuje kao
/// prazno stanje (<c>StudentMaterialListView</c>, tačke 2 i 3).
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005).
/// </summary>
public sealed class ListPublishedMaterialsForStudentHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IMembershipReader _memberships;

    public ListPublishedMaterialsForStudentHandler(
        IMaterialRepository materials,
        IMembershipReader memberships)
    {
        _materials = materials;
        _memberships = memberships;
    }

    /// <summary>
    /// Vraća objavljene materijale izvođenja; prazna lista znači da objavljenih materijala nema.
    /// Neuspeh (vrednost je prazna lista): <c>zahtev.otkazan</c> (proverava se pre svega ostalog),
    /// <c>materijal.pristup_odbijen</c> (korisnik ili izvođenje nisu zadati, ili korisnik nije
    /// aktivan student izvođenja).
    /// </summary>
    public async Task<MaterialResult<IReadOnlyList<StudentMaterialListItem>>> HandleAsync(
        ListPublishedMaterialsForStudentQuery query,
        CancellationToken cancellationToken = default)
    {
        // Otkazan zahtev se proverava prvi, da se ne prijavi kao odbijen pristup (isto kao US-03).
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
                "materijal.pristup_odbijen",
                "Listu materijala mogu da vide samo studenti upisani na izvođenje predmeta.");
        }

        var listed = await _materials.ListByOfferingAsync(query.CourseOfferingId, cancellationToken);
        if (listed.IsFailure)
            return Failure(listed.Error.Code, listed.Error.Message);

        IReadOnlyList<StudentMaterialListItem> visible = listed.Value
            .Where(m => m.CourseOfferingId == query.CourseOfferingId
                && m.PublicationState.IsVisibleToStudents())
            .OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(m => m.Id)
            .Select(m => new StudentMaterialListItem(m.Id, m.Name, m.Description))
            .ToArray();

        return MaterialResult<IReadOnlyList<StudentMaterialListItem>>.Success(visible);
    }

    private static MaterialResult<IReadOnlyList<StudentMaterialListItem>> Failure(string code, string message) =>
        MaterialResult<IReadOnlyList<StudentMaterialListItem>>.Failure(
            code,
            message,
            Array.Empty<StudentMaterialListItem>());
}

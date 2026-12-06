using Application.Access;
using Application.Courses;
using Application.Search;
using Domain.Search;

namespace Infrastructure.Search;

/// <summary>
/// Izvor izvođenja predmeta za pretragu (ST-018, KT2 US-12), preko postojećih
/// predmeta tima ST-003 (<see cref="ICourseReader"/>). Do uvođenja posebnog
/// modela izvođenja id predmeta se koristi i kao id izvođenja, kao u DemoData.
/// Aktivan predmet je objavljen, neaktivan povučen; prava pristupa primenjuje pretraga (US-15).
/// Ne baca izuzetke.
/// </summary>
public sealed class OfferingSearchSource : ISearchableContentSource
{
    private readonly ICourseReader _courses;

    public OfferingSearchSource(ICourseReader courses)
    {
        _courses = courses;
    }

    public ContentType Type => ContentType.CourseOffering;

    public async Task<IReadOnlyList<SearchableItem>> SearchAsync(
        string text,
        Guid? offeringId,
        CancellationToken cancellationToken = default)
    {
        var term = text?.Trim() ?? string.Empty;
        if (term.Length == 0)
            return Array.Empty<SearchableItem>();

        var courses = await _courses.ListAsync(cancellationToken);

        return courses
            .Where(c => offeringId is null || c.Id == offeringId)
            .Select(c => new SearchableItem(
                c.Id,
                ContentType.CourseOffering,
                c.Id,
                $"{c.Code} {c.Name}",
                c.Description,
                c.IsActive ? ContentState.Published : ContentState.Withdrawn))
            .Where(i => i.IsComplete)
            .Where(i =>
                i.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                i.Description.Contains(term, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }
}

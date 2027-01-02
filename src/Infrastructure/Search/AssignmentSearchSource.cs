using Application.Access;
using Application.Search;
using Domain.Assignments;
using Domain.Search;

namespace Infrastructure.Search;

/// <summary>
/// Izvor zadataka za pretragu (ST-018, KT2 US-13), preko zadataka tima ST-011.
/// Traži po nazivu i opisu, bez obzira na velika i mala slova.
/// Status zadatka (nacrt/objavljen) prenosi se u stanje sadržaja, a prava
/// pristupa primenjuje pretraga (US-15). Ne baca izuzetke.
/// </summary>
public sealed class AssignmentSearchSource : ISearchableContentSource
{
    private readonly IAssignmentListReader _assignments;

    public AssignmentSearchSource(IAssignmentListReader assignments)
    {
        _assignments = assignments;
    }

    public ContentType Type => ContentType.Assignment;

    public async Task<IReadOnlyList<SearchableItem>> SearchAsync(
        string text,
        Guid? offeringId,
        CancellationToken cancellationToken = default)
    {
        var term = text?.Trim() ?? string.Empty;
        if (term.Length == 0)
            return Array.Empty<SearchableItem>();

        var assignments = await _assignments.ListAsync(cancellationToken);

        return assignments
            .Where(a => offeringId is null || a.CourseOfferingId == offeringId)
            .Select(a => new SearchableItem(
                a.Id,
                ContentType.Assignment,
                a.CourseOfferingId,
                a.Title,
                a.Description,
                ToContentState(a.Status)))
            .Where(i => i.IsComplete)
            .Where(i =>
                i.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                i.Description.Contains(term, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }

    /// <summary>
    /// Objavljen zadatak je objavljen sadržaj; sve ostalo se tretira kao nacrt,
    /// pa ga student ne vidi (sigurnija strana).
    /// </summary>
    public static ContentState ToContentState(AssignmentStatus status) =>
        status == AssignmentStatus.Published ? ContentState.Published : ContentState.Draft;
}

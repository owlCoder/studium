using Application.Access;
using Application.Announcements;
using Application.Search;
using Domain.Announcements;
using Domain.Search;

namespace Infrastructure.Search;

public sealed class AnnouncementSearchSource : ISearchableContentSource
{
    private readonly IAnnouncementRepository _announcements;

    public AnnouncementSearchSource(IAnnouncementRepository announcements)
    {
        _announcements = announcements;
    }

    public ContentType Type => ContentType.Announcement;

    public async Task<IReadOnlyList<SearchableItem>> SearchAsync(string text, Guid? offeringId, CancellationToken cancellationToken = default)
    {
        var term = text.Trim();
        if (term.Length == 0)
        {
            return Array.Empty<SearchableItem>();
        }

        var announcements = await _announcements.ListAllAsync(cancellationToken);
        return announcements
            .Where(a => !offeringId.HasValue || a.OfferingId == offeringId.Value)
            .Where(a => a.Title.Contains(term, StringComparison.OrdinalIgnoreCase) || a.Body.Contains(term, StringComparison.OrdinalIgnoreCase))
            .Select(a => new SearchableItem(a.Id, ContentType.Announcement, a.OfferingId, a.Title, a.Body, ToContentState(a.State)))
            .ToArray();
    }

    private static ContentState ToContentState(AnnouncementState state)
    {
        return state switch
        {
            AnnouncementState.Draft => ContentState.Draft,
            AnnouncementState.Published => ContentState.Published,
            _ => ContentState.Withdrawn
        };
    }
}

using Application.Search;
using Domain.Search;

namespace Infrastructure.Search;

/// <summary>
/// Memorijski izvor obaveštenja na predmetu za pretragu (ST-018, KT2 US-14).
/// Radi iza istog interfejsa kao ostali izvori, pa se kasnije menja pravim
/// podacima iz ST-008 bez izmene pretrage. Prava pristupa primenjuje pretraga (US-15).
/// Ne baca izuzetke: bez podataka je prazan, a nepotpune stavke preskače.
/// </summary>
public sealed class InMemoryAnnouncementSearchSource : ISearchableContentSource
{
    private readonly IReadOnlyList<SearchableItem> _announcements;

    public InMemoryAnnouncementSearchSource(IEnumerable<SearchableItem?>? announcements)
    {
        _announcements = (announcements ?? Array.Empty<SearchableItem?>())
            .OfType<SearchableItem>()
            .Where(a => a.Type == ContentType.Announcement && a.IsComplete)
            .ToArray();
    }

    public ContentType Type => ContentType.Announcement;

    public Task<IReadOnlyList<SearchableItem>> SearchAsync(
        string text,
        Guid? offeringId,
        CancellationToken cancellationToken = default)
    {
        var term = text?.Trim() ?? string.Empty;
        if (term.Length == 0)
            return Task.FromResult<IReadOnlyList<SearchableItem>>(Array.Empty<SearchableItem>());

        IReadOnlyList<SearchableItem> result = _announcements
            .Where(a => offeringId is null || a.OfferingId == offeringId)
            .Where(a =>
                a.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.Description.Contains(term, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        return Task.FromResult(result);
    }
}

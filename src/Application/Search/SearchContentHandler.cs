using Application.Access;
using Domain.Search;

namespace Application.Search;

/// <summary>
/// Pretraga sadržaja koja poštuje prava pristupa (ST-018, KT2 US-15).
/// Tok: proveri upit, pitaj samo izvore izabranih vrsta, zadrži samo ono
/// što korisnik sme da vidi, pa tek onda prebroj i napravi rezultate.
/// Neispravan upit vraća razlog bez čitanja izvora i bez izuzetka.
/// Student vidi samo sadržaj izvođenja na kojima ima aktivan upis (US-18);
/// to odlučuje IContentAccessPolicy, a pretraga tuđeg izvođenja vraća prazno.
/// Sprint 3, US-05: rezultati se vraćaju po stranama od najviše <see cref="PageSize"/>,
/// a ukupan broj pogodaka i dalje broji samo ono što korisnik sme da vidi.
/// </summary>
public sealed class SearchContentHandler
{
    /// <summary>Najviše rezultata na jednoj strani (sprint 3, US-05).</summary>
    public const int PageSize = 20;

    private readonly IReadOnlyList<ISearchableContentSource> _sources;
    private readonly IContentAccessPolicy _access;

    public SearchContentHandler(
        IEnumerable<ISearchableContentSource> sources,
        IContentAccessPolicy access)
    {
        // Bez izvora (null) pretraga vraća prazno umesto da pukne.
        _sources = (sources ?? Enumerable.Empty<ISearchableContentSource>()).ToList();
        _access = access;
    }

    public async Task<SearchContentResult> HandleAsync(
        SearchContentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request?.User is null)
            return SearchContentResult.Invalid("Korisnik mora biti zadat.");

        if (request.Page < 1)
            return SearchContentResult.Invalid("Broj strane mora biti 1 ili veći.");

        // Proveru teksta, izvođenja i vrsta radi sam upit (SearchQuery.TryCreate), bez izuzetka.
        if (!SearchQuery.TryCreate(request.Text, request.OfferingId, request.Types, out var query, out var queryError))
            return SearchContentResult.Invalid(queryError);

        var user = request.User;

        // Pravo pristupa se pita jednom po paru (izvođenje, stanje), ne za svaku stavku.
        var decisions = new Dictionary<(Guid OfferingId, ContentState State), bool>();
        var allowed = new List<SearchableItem>();

        // US-18: pretraga tuđeg izvođenja odmah vraća prazno, bez čitanja izvora,
        // pa ni broj pogodaka ne otkriva šta tamo postoji.
        if (query.OfferingId is { } offeringId)
        {
            var canViewOffering = await _access.CanViewAsync(
                user, offeringId, ContentState.Published, cancellationToken);
            decisions[(offeringId, ContentState.Published)] = canViewOffering;

            if (!canViewOffering)
                return SearchContentResult.Found(Array.Empty<SearchResultDto>(), 0, request.Page, PageSize);
        }

        foreach (var source in _sources.Where(s => query.Includes(s.Type)))
        {
            var items = await source.SearchAsync(query.Text, query.OfferingId, cancellationToken);

            foreach (var item in items)
            {
                var key = (item.OfferingId, item.State);
                if (!decisions.TryGetValue(key, out var canView))
                {
                    canView = await _access.CanViewAsync(user, item.OfferingId, item.State, cancellationToken);
                    decisions[key] = canView;
                }

                if (canView)
                    allowed.Add(item);
            }
        }

        var ordered = allowed
            .OrderBy(i => i.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        // Strana posle poslednje vraća praznu listu, bez greške.
        // long sprečava prelivanje kada je broj strane ogroman.
        var skip = (long)(request.Page - 1) * PageSize;
        var pageItems = skip >= ordered.Count
            ? new List<SearchResultDto>()
            : ordered
                .Skip((int)skip)
                .Take(PageSize)
                .Select(i => SearchResultDto.FromItem(i, query.Text))
                .ToList();

        return SearchContentResult.Found(pageItems, ordered.Count, request.Page, PageSize);
    }
}

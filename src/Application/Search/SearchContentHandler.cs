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
/// </summary>
public sealed class SearchContentHandler
{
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
                return SearchContentResult.Found(Array.Empty<SearchResultDto>());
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

        var results = allowed
            .OrderBy(i => i.Title, StringComparer.CurrentCultureIgnoreCase)
            .Select(i => SearchResultDto.FromItem(i, query.Text))
            .ToList();

        return SearchContentResult.Found(results);
    }
}

using System.Security.Claims;
using Application.Access;
using Application.Search;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SearchContentType = Domain.Search.ContentType;

namespace Api.Controllers;

/// <summary>
/// Pretraga sadržaja (ST-018, KT2 US-16): GET /api/search?q=&amp;offeringId=&amp;types=&amp;page=
/// Pretraga samo čita podatke. Neispravan upit vraća 400 sa porukom, bez izuzetka.
/// </summary>
[Authorize]
[ApiController]
[Route("api/search")]
public sealed class SearchController : ControllerBase
{
    private readonly SearchContentHandler _search;
    private readonly IUserRoleReader _roles;

    public SearchController(SearchContentHandler search, IUserRoleReader roles)
    {
        _search = search;
        _roles = roles;
    }

    /// <param name="q">Tekst koji se traži u nazivu i opisu.</param>
    /// <param name="offeringId">Opciono: traži se samo na tom izvođenju.</param>
    /// <param name="types">Opciono: vrste odvojene zarezom, npr. "Assignment,Material".</param>
    /// <param name="page">Opciono: strana rezultata, od 1 (najviše 20 po strani).</param>
    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] string? q,
        [FromQuery] Guid? offeringId,
        [FromQuery] string? types,
        [FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(new { message = "Korisnik nije autentifikovan." });

        if (!TryParseTypes(types, out var selectedTypes))
            return BadRequest(new { message = "Nepoznata vrsta sadržaja." });

        var role = await _roles.GetRoleAsync(userId, cancellationToken);
        var request = new SearchContentRequest(new UserContext(userId, role), q, offeringId, selectedTypes, page);
        var result = await _search.HandleAsync(request, cancellationToken);

        if (!result.IsValid)
            return BadRequest(new { message = result.Error });

        return Ok(new
        {
            totalCount = result.TotalCount,
            page = result.Page,
            pageSize = result.PageSize,
            hasNextPage = result.HasNextPage,
            items = result.Items.Select(i => new
            {
                id = i.Id,
                title = i.Title,
                type = i.Type.ToString(),
                snippet = i.Snippet,
                link = i.Link
            })
        });
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out userId) && userId != Guid.Empty;
    }

    /// <summary>
    /// Prazno = sve vrste. Svaka vrednost mora biti ime vrste (bez obzira na slova), ne broj.
    /// </summary>
    private static bool TryParseTypes(string? raw, out IReadOnlyCollection<SearchContentType>? types)
    {
        types = null;
        if (string.IsNullOrWhiteSpace(raw))
            return true;

        var selected = new List<SearchContentType>();
        foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (int.TryParse(part, out _) ||
                !Enum.TryParse<SearchContentType>(part, ignoreCase: true, out var type) ||
                !Enum.IsDefined(type))
                return false;

            selected.Add(type);
        }

        types = selected;
        return true;
    }
}

using Application.TeachingSessions;

namespace Api.TeachingSessions;

/// <summary>
/// Termini izvođenja za izabrani dan (ST-031), sa otkazanima odvojeno.
/// Primer: <c>GET /offerings/{offeringId}/sessions?date=2026-11-07</c>.
/// </summary>
/// <remarks>
/// 200: dve liste, aktivni i otkazani; prazan dan daje prazne liste, a ne grešku.
/// 400: datum nije zadat ili nije u obliku gggg-mm-dd. 401: bez prijave.
/// </remarks>
public static class SessionsForDayEndpoints
{
    public static RouteGroupBuilder MapSessionsForDay(this RouteGroupBuilder group)
    {
        group.MapGet("/offerings/{offeringId:guid}/sessions", GetAsync);
        return group;
    }

    private static async Task<IResult> GetAsync(
        Guid offeringId,
        string? date,
        SearchSessionsHandler handler,
        CancellationToken cancellationToken)
    {
        // Samo gggg-mm-dd: oblik 07.11.2026 bi se inače protumačio kao 11. jul.
        if (!TeachingInputLimits.TryParseDay(date, out var day))
            return TeachingProblems.Invalid("Datum mora biti zadat u obliku gggg-mm-dd, npr. 2026-11-07.");

        var result = await handler.HandleAsync(offeringId, day, cancellationToken);
        return Results.Ok(SessionsForDayResponse.From(result));
    }
}

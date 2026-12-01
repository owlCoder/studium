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
        DateOnly date,
        SearchSessionsHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(offeringId, date, cancellationToken);
        return Results.Ok(SessionsForDayResponse.From(result));
    }
}

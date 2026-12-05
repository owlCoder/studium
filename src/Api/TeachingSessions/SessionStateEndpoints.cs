using System.Security.Claims;
using Application.TeachingSessions;

namespace Api.TeachingSessions;

/// <summary>
/// Održan ili otkazan termin (ST-031).
/// </summary>
/// <remarks>
/// 200: novo stanje termina; 401: bez prijave; 403: korisnik ne predaje na izvođenju termina;
/// 404: termin ne postoji;
/// 409: prelaz nije dozvoljen, termin ostaje nepromenjen.
/// </remarks>
public static class SessionStateEndpoints
{
    public static RouteGroupBuilder MapSessionStateChanges(this RouteGroupBuilder group)
    {
        group.MapPost("/sessions/{sessionId:guid}/held", MarkHeldAsync);
        group.MapPost("/sessions/{sessionId:guid}/cancel", CancelAsync);
        return group;
    }

    private static async Task<IResult> MarkHeldAsync(
        Guid sessionId,
        ClaimsPrincipal user,
        ISessionRepository sessions,
        ITeachingStaffAccess staff,
        MarkSessionHeldHandler handler,
        CancellationToken cancellationToken)
    {
        if (await sessions.GetByIdAsync(sessionId, cancellationToken) is not { } existing)
            return TeachingProblems.SessionNotFound();

        if (await TeachingAccess.CheckAsync(user, existing.OfferingId, staff, cancellationToken) is { } denied)
            return denied;

        try
        {
            var session = await handler.HandleAsync(sessionId, cancellationToken);
            return Results.Ok(SessionResponse.From(session));
        }
        catch (InvalidOperationException exception)
        {
            return TeachingProblems.Rejected(exception.Message);
        }
    }

    /// <summary>
    /// Otkazan termin ostaje u istoriji; ništa se ne briše.
    /// </summary>
    private static async Task<IResult> CancelAsync(
        Guid sessionId,
        ClaimsPrincipal user,
        ISessionRepository sessions,
        ITeachingStaffAccess staff,
        CancelSessionHandler handler,
        CancellationToken cancellationToken)
    {
        if (await sessions.GetByIdAsync(sessionId, cancellationToken) is not { } existing)
            return TeachingProblems.SessionNotFound();

        if (await TeachingAccess.CheckAsync(user, existing.OfferingId, staff, cancellationToken) is { } denied)
            return denied;

        try
        {
            var session = await handler.HandleAsync(sessionId, cancellationToken);
            return Results.Ok(SessionResponse.From(session));
        }
        catch (InvalidOperationException exception)
        {
            return TeachingProblems.Rejected(exception.Message);
        }
    }
}

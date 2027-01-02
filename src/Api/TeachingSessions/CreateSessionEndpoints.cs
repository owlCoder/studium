using System.Security.Claims;
using Application.TeachingSessions;

namespace Api.TeachingSessions;

/// <summary>
/// Unos termina (ST-031). Nov termin je u stanju Planiran.
/// </summary>
/// <remarks>
/// 201: termin je sačuvan; 400: neispravni podaci (završetak nije posle početka,
/// izvođenje ne postoji, grupa ne pripada izvođenju, nema vrste nastave,
/// nema početka ili završetka, ograničenja iz <see cref="TeachingInputLimits"/>,
/// telo nije ispravan JSON); 415: telo nije JSON (<see cref="TeachingRequestBody"/>);
/// 401: bez prijave; 403: korisnik ne predaje na tom izvođenju. Odbijen termin se ne čuva.
/// </remarks>
public static class CreateSessionEndpoints
{
    public static RouteGroupBuilder MapCreateSession(this RouteGroupBuilder group)
    {
        group.MapPost("/sessions", CreateAsync);
        return group;
    }

    private static async Task<IResult> CreateAsync(
        HttpRequest httpRequest,
        ClaimsPrincipal user,
        ITeachingStaffAccess staff,
        CreateSessionHandler handler,
        CancellationToken cancellationToken)
    {
        var (request, unreadable) = await TeachingRequestBody.ReadAsync<CreateSessionRequest>(httpRequest, cancellationToken);
        if (request is null)
            return unreadable!;

        if (TeachingInputLimits.CheckSession(request) is { } invalid)
            return TeachingProblems.Invalid(invalid);

        if (await TeachingAccess.CheckAsync(user, request.OfferingId, staff, cancellationToken) is { } denied)
            return denied;

        try
        {
            var session = await handler.HandleAsync(
                new CreateSessionCommand(
                    request.Kind ?? string.Empty,
                    request.OfferingId,
                    request.GroupId,
                    request.StartsAt!.Value,
                    request.EndsAt!.Value,
                    request.Location ?? string.Empty),
                cancellationToken);

            return Results.Created($"/sessions/{session.Id}", SessionResponse.From(session));
        }
        catch (ArgumentException exception)
        {
            return TeachingProblems.Invalid(exception);
        }
        catch (InvalidOperationException exception)
        {
            // Izvođenje ne postoji ili grupa ne pripada izvođenju: greška u podacima zahteva.
            return TeachingProblems.Invalid(exception.Message);
        }
    }
}

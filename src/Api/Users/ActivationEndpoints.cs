using System.Security.Claims;
using Application.Users;

namespace Api.Users;

public sealed record ActivateRequest(string Code);

public static class ActivationEndpoints
{
    public static IEndpointRouteBuilder MapActivationEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/users/{userId:guid}/activation-code", async (
            Guid userId, HttpContext http, IssueActivationCodeHandler handler, CancellationToken ct) =>
        {
            if (!TryResolveActorId(http, out var actorId))
            {
                return Results.Unauthorized();
            }
            try
            {
                var code = await handler.HandleAsync(actorId, userId, ct);
                return Results.Created($"/users/{userId}", new { code = code.Code, expiresAtUtc = code.ExpiresAtUtc });
            }
            catch (ActorNotAuthenticatedException) { return Results.Unauthorized(); }
            catch (ActorNotAuthorizedException ex)
            {
                return Results.Json(new { error = ex.Message }, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
            catch (InvalidOperationException ex) { return Results.Conflict(new { error = ex.Message }); }
        });

        // Korisnik aktivira nalog kodom (javno: sam kod je dokaz).
        app.MapPost("/users/activate", async (
            ActivateRequest request, ActivateWithCodeHandler handler, CancellationToken ct) =>
        {
            try
            {
                var user = await handler.HandleAsync(request.Code, ct);
                return Results.Ok(new { user.Id, user.Username, user.IsActivated });
            }
            catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
            catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
            catch (InvalidOperationException ex) { return Results.Conflict(new { error = ex.Message }); }
        });

        return app;
    }

    private static bool TryResolveActorId(HttpContext context, out Guid actorId)
    {
        if (context.User.Identity?.IsAuthenticated == true &&
            Guid.TryParse(context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out actorId) &&
            actorId != Guid.Empty)
        {
            return true;
        }

        actorId = Guid.Empty;
        return false;
    }
}

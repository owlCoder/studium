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
            var result = await handler.HandleAsync(actorId, userId, ct);
            if (!result.IsSuccess)
            {
                return ActivationErrorResults.From(result.Error.Code);
            }
            var code = result.Value;
            return Results.Created($"/users/{userId}", new { code = code.Code, expiresAtUtc = code.ExpiresAtUtc });
        });

        app.MapPost("/users/activate", async (
            ActivateRequest request, ActivateWithCodeHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(request.Code, ct);
            if (!result.IsSuccess)
            {
                return ActivationErrorResults.From(result.Error.Code);
            }
            var user = result.Value;
            return Results.Ok(new { user.Id, user.Username, user.IsActivated });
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

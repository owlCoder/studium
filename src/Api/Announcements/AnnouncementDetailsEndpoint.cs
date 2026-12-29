using System.Security.Claims;
using Api.Home;
using Api.Identity;
using Application.Announcements;

namespace Api.Announcements;

public static class AnnouncementDetailsEndpoint
{
    public static IEndpointRouteBuilder MapAnnouncementDetailsEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/obavestenja/{id:guid}", async (
            Guid id,
            ClaimsPrincipal user,
            GetAnnouncementHandler handler,
            CancellationToken cancellationToken) =>
        {
            if (!user.TryGetSessionUserId(out var userId))
            {
                return Results.Unauthorized();
            }

            var result = await handler.HandleAsync(userId, id, cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.NotFound(new { error = result.Error });
        })
        .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        return app;
    }
}

using System.Security.Claims;
using Api.Home;
using Api.Identity;
using Application.Announcements;

namespace Api.Announcements;

public static class StudentAnnouncementsEndpoint
{
    public static IEndpointRouteBuilder MapStudentAnnouncementsEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/obavestenja", async (ClaimsPrincipal user, ListStudentAnnouncementsHandler handler, CancellationToken cancellationToken) =>
        {
            if (!user.TryGetSessionUserId(out var userId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await handler.HandleAsync(userId, cancellationToken));
        })
        .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        return app;
    }
}

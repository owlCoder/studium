using System.Security.Claims;
using Api.Home;
using Api.Identity;
using Application.Announcements;

namespace Api.Announcements;

public static class EditAnnouncementEndpoint
{
    public static IEndpointRouteBuilder MapEditAnnouncementEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPut("/api/obavestenja/{id:guid}", async (
            Guid id,
            EditAnnouncementRequest request,
                        ClaimsPrincipal user,
            EditAnnouncementHandler handler,
            CancellationToken cancellationToken) =>
        {
            if (!user.TryGetSessionUserId(out var userId))
            {
                return Results.Unauthorized();
            }

            var result = await handler.HandleAsync(userId, id, request.Title, request.Body, cancellationToken);
            if (result.IsSuccess)
            {
                return Results.NoContent();
            }


            if (result.Error == AnnouncementAccessErrorCodes.AccessDenied)
            {
                return Results.Json(new { error = result.Error }, statusCode: StatusCodes.Status403Forbidden);
            }

            return result.Error == AnnouncementRepositoryErrorCodes.NotFound
                ? Results.NotFound(new { error = result.Error })
                : Results.BadRequest(new { error = result.Error });
        })
        .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        return app;
    }
}

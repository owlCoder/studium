using System.Security.Claims;
using Api.Home;
using Api.Identity;
using Application.Announcements;

namespace Api.Announcements;
public static class StaffAnnouncementsEndpoint
{
    public static IEndpointRouteBuilder MapStaffAnnouncementsEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/izvodjenja/{offeringId:guid}/obavestenja", async (
            Guid offeringId,
            HttpRequest request,
            ClaimsPrincipal user,
            IListStaffAnnouncements handler,
            CancellationToken cancellationToken) =>
        {
            if (!user.TryGetSessionUserId(out var userId))
            {
                return Results.Unauthorized();
            }
            var stateFilter = request.Query["stanje"].ToString();
            var result = await handler.HandleAsync(userId, offeringId, stateFilter, cancellationToken);
            if (result.IsSuccess)
            {
                return Results.Ok(result.Value);
            }

            if (result.Error == AnnouncementAccessErrorCodes.AccessDenied)
            {
                return Results.Json(new { error = result.Error }, statusCode: StatusCodes.Status403Forbidden);
            }

            return Results.BadRequest(new { error = result.Error });
        })
        .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        return app;
    }
}

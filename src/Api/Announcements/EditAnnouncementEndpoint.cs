using Api.Home;
using Application.Announcements;

namespace Api.Announcements;

public static class EditAnnouncementEndpoint
{
    public static IEndpointRouteBuilder MapEditAnnouncementEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPut("/api/obavestenja/{id:guid}", async (
            Guid id,
            EditAnnouncementRequest request,
            EditAnnouncementHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, request.Title, request.Body, cancellationToken);
            if (result.IsSuccess)
            {
                return Results.NoContent();
            }

            return result.Error == AnnouncementRepositoryErrorCodes.NotFound
                ? Results.NotFound(new { error = result.Error })
                : Results.BadRequest(new { error = result.Error });
        })
        .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        return app;
    }
}

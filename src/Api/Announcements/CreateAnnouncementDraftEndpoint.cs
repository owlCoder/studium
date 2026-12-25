using System.Security.Claims;
using Api.Home;
using Api.Identity;
using Application.Announcements;

namespace Api.Announcements;
public static class CreateAnnouncementDraftEndpoint
{
    public static IEndpointRouteBuilder MapCreateAnnouncementDraftEndpoint(this IEndpointRouteBuilder app)
    {

        app.MapPost("/api/izvodjenja/{offeringId:guid}/obavestenja", async (
            Guid offeringId,
            CreateAnnouncementDraftRequest request,
            ClaimsPrincipal user,
            ICreateAnnouncementDraft handler,
            CancellationToken cancellationToken) =>
        {
            if (!user.TryGetSessionUserId(out var userId))
            {
                return Results.Unauthorized();
            }


            var result = await handler.HandleAsync(userId, offeringId, request.Title, request.Body, cancellationToken);
            if (result.IsSuccess)
            {
                var draft = result.Value!;
                return Results.Created($"/api/obavestenja/{draft.Id}", draft);
            }

            if (result.Error == AnnouncementAccessErrorCodes.AccessDenied)
            {
                return Results.Json(new { error = result.Error }, statusCode: StatusCodes.Status403Forbidden);

            }


            if (result.Error == AnnouncementRepositoryErrorCodes.StorageUnavailable)
            {
                return Results.Json(new { error = result.Error }, statusCode: StatusCodes.Status500InternalServerError);
            }

            return Results.BadRequest(new { error = result.Error });
        })
        .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);


        return app;


    }
}


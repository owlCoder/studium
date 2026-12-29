using System.Security.Claims;
using Api.Home;
using Api.Identity;
using Application.Announcements;
using Domain.Announcements;
using Domain.Common;

namespace Api.Announcements;

/// <summary>
/// US-8.3: objava nacrta i povlačenje objavljenog obaveštenja.
/// Nedozvoljen prelaz stanja vraća 409 sa kodom i jasnom porukom.
/// </summary>
public static class AnnouncementPublicationEndpoints
{
    public static IEndpointRouteBuilder MapAnnouncementPublicationEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/obavestenja/{id:guid}/objava", async (
            Guid id,
            ClaimsPrincipal user,
            PublishAnnouncementHandler handler,
            AnnouncementPublishedNotifier notifier,
            CancellationToken cancellationToken) =>
        {
            if (!user.TryGetSessionUserId(out var userId))
            {
                return Results.Unauthorized();
            }

            var result = await handler.HandleAsync(userId, id, cancellationToken);
            if (result.IsSuccess)
            {
                await notifier.HandleAsync(id, cancellationToken);
            }
            return ToHttp(result);
        })
        .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        app.MapPost("/api/obavestenja/{id:guid}/povlacenje", async (
            Guid id,
            ClaimsPrincipal user,
            WithdrawAnnouncementHandler handler,
            CancellationToken cancellationToken) =>
        {
            if (!user.TryGetSessionUserId(out var userId))
            {
                return Results.Unauthorized();
            }

            var result = await handler.HandleAsync(userId, id, cancellationToken);
            return ToHttp(result);
        })
        .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        return app;
    }

    private static IResult ToHttp(Result result)
    {
        if (result.IsSuccess)
        {
            return Results.NoContent();
        }
        if (result.Error == AnnouncementAccessErrorCodes.AccessDenied)
        {
            return Results.Json(new { error = result.Error }, statusCode: StatusCodes.Status403Forbidden);
        }
        if (result.Error == AnnouncementRepositoryErrorCodes.NotFound)
        {
            return Results.NotFound(new { error = result.Error });
        }

        var message = AnnouncementPublication.MessageFor(result.Error);
        if (message.Length > 0)
        {
            return Results.Conflict(new { error = result.Error, message });
        }

        return Results.BadRequest(new { error = result.Error });
    }
}

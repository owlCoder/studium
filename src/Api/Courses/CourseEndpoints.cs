
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Application.Courses;
using Application.Users;

namespace Api.Courses;

public static class CourseEndpoints
{
    public static IEndpointRouteBuilder MapCourseEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPut("/courses/{courseId:guid}", UpdateCourseAsync);

        return app;
    }

    private static async Task<IResult> UpdateCourseAsync(
        Guid courseId,
        UpdateCourseRequest request,
        HttpContext httpContext,
        UpdateCourseHandler handler,
        AdministratorGuard administratorGuard,
        CancellationToken cancellationToken)
    {
        var userIdClaim = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (httpContext.User.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(userIdClaim, out var userId) ||
            userId == Guid.Empty)
        {
            return Results.Unauthorized();
        }

        try
        {
            await administratorGuard.EnsureAdministratorAsync(userId, cancellationToken);

            await handler.HandleAsync(
                new UpdateCourseCommand(
                    courseId,
                    request.Code ?? string.Empty,
                    request.Name ?? string.Empty,
                    request.Description ?? string.Empty),
                cancellationToken);

            return Results.NoContent();
        }
        catch (ActorNotAuthenticatedException)
        {
            return Results.Unauthorized();
        }
        catch (ActorNotAuthorizedException ex)
        {
            return Results.Problem(
                detail: ex.Message,
                statusCode: StatusCodes.Status403Forbidden);
        }
        catch (KeyNotFoundException ex)
        {
            return Results.NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { message = ex.Message });
        }
    }
}

public sealed record UpdateCourseRequest(
    string? Code,
    string? Name,
    string? Description);

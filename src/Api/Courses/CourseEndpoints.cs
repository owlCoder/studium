
using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Application.Courses;
using Application.Users;
using Domain.Common;

namespace Api.Courses;

public static class CourseEndpoints
{
    public static IEndpointRouteBuilder MapCourseEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPut("/courses/{courseId:guid}", UpdateCourseAsync);
        return app;
    }

    private static async Task<IResult> UpdateCourseAsync(Guid courseId, UpdateCourseRequest request, HttpContext httpContext, UpdateCourseHandler handler, AdministratorGuard administratorGuard, CancellationToken cancellationToken)
    {
        var userIdClaim = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (httpContext.User.Identity?.IsAuthenticated != true || !Guid.TryParse(userIdClaim, out var userId) || userId == Guid.Empty)
            return Results.Unauthorized();

        try
        {
            await administratorGuard.EnsureAdministratorAsync(userId, cancellationToken);
        }
        catch (ActorNotAuthenticatedException)
        {
            return Results.Unauthorized();
        }
        catch (ActorNotAuthorizedException ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
        }

        var result = await handler.HandleAsync(new UpdateCourseCommand(courseId, request.Code ?? string.Empty, request.Name ?? string.Empty, request.Description ?? string.Empty), cancellationToken);

        if (result.IsSuccess)
            return Results.NoContent();

        return result.ErrorCode switch
        {
            CourseErrorCodes.CourseNotFound => Results.NotFound(new { message = result.Error }),
            CourseErrorCodes.DuplicateCourseCode => Results.Conflict(new { message = result.Error }),
            CourseErrorCodes.CourseCodeLocked => Results.Conflict(new { message = result.Error }),
            CourseErrorCodes.InvalidCourseData => Results.BadRequest(new { message = result.Error }),
            _ => Results.BadRequest(new { message = result.Error })
        };
    }
}

public sealed record UpdateCourseRequest(string? Code, string? Name, string? Description);

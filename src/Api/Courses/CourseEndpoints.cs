using Application.Courses;
using Api.Identity;
using Application.Users;
namespace Api.Courses;
/// HTTP endpointi ST-003 (pretraga i prikaz predmeta). Poslovna pravila su u slučajevima
/// upotrebe (Application); endpointi samo pozivaju handler i prevode ishod u HTTP odgovor.

public static class CourseEndpoints
{
    public static IEndpointRouteBuilder MapCourseEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/courses", SearchAsync);
        app.MapGet("/courses/{id:guid}", GetAsync);
        app.MapPut("/courses/{id:guid}", UpdateAsync);

        return app;
    }

    private static async Task<IResult> SearchAsync(string? query, SearchCoursesHandler handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(query, cancellationToken);

        return result.IsSuccess
         ? Results.Ok(result.Value)
         : CourseUpdateErrorResults.From(result.Error);
    }
    private static async Task<IResult> GetAsync(Guid id, GetCourseHandler handler,CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(id, cancellationToken);

        return result.IsSuccess
         ? Results.Ok(result.Value)
         : CourseUpdateErrorResults.From(result.Error);
    }

    private static async Task<IResult> UpdateAsync(
    Guid id,
    UpdateCourseRequest request,
    HttpContext httpContext,
    UpdateCourseHandler handler,
    AdministratorGuard administratorGuard,
    CancellationToken cancellationToken)
    {
        if (!httpContext.User.TryGetSessionUserId(out var userId))
        {
            return Results.Unauthorized();
        }

        try
        {
            await administratorGuard.EnsureAdministratorAsync(
                userId,
                cancellationToken);
        }
        catch (ActorNotAuthenticatedException)
        {
            return Results.Unauthorized();
        }
        catch (ActorNotAuthorizedException)
        {
            return Results.Forbid();
        }

        var command = new UpdateCourseCommand(
            id,
            request.Code ?? string.Empty,
            request.Name ?? string.Empty,
            request.Description ?? string.Empty);

        var result = await handler.HandleAsync(
            command,
            cancellationToken);

        return result.IsSuccess
            ? Results.NoContent()
            : CourseUpdateErrorResults.From(result.Error);
    }
}

public sealed record UpdateCourseRequest(
    string? Code,
    string? Name,
    string? Description);

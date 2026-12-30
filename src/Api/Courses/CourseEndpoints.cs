
using Api.Courses.Access;
using Application.Courses;
using Domain.Users;

namespace Api.Courses;

/// <summary>
/// HTTP endpointi za pretragu, prikaz i izmenu predmeta.
/// Poslovna pravila se nalaze u Application sloju.
/// </summary>
public static class CourseEndpoints
{
    public static IEndpointRouteBuilder MapCourseEndpoints(this IEndpointRouteBuilder app)
    {
        // ST-003: katalogom predmeta upravlja samo aktivan administrator.
        app.MapGet("/courses", SearchAsync)
            .RequireRoles(UserRole.Administrator);
        app.MapGet("/courses/{id:guid}", GetAsync)
            .RequireRoles(UserRole.Administrator);
        app.MapPut("/courses/{id:guid}", UpdateAsync)
            .RequireRoles(UserRole.Administrator);

        return app;
    }

    private static async Task<IResult> SearchAsync(string? query, SearchCoursesHandler handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(query, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : CourseErrorResults.From(result.Error);
    }

    private static async Task<IResult> GetAsync(Guid id, GetCourseHandler handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(id, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : CourseErrorResults.From(result.Error);
    }

    private static async Task<IResult> UpdateAsync(Guid id, UpdateCourseRequest request, UpdateCourseHandler handler, CancellationToken cancellationToken)
    {
        var command = new UpdateCourseCommand(id, request.Code ?? string.Empty, request.Name ?? string.Empty, request.Description ?? string.Empty);

        var result = await handler.HandleAsync(command, cancellationToken);

        return result.IsSuccess
            ? Results.NoContent()
            : CourseUpdateErrorResults.From(result.Error);
    }
}

public sealed record UpdateCourseRequest(string? Code, string? Name, string? Description);

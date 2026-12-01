using Api.Access;
using Application.Courses;
using Domain.Users;

namespace Api.Courses;

public static class CourseEndpoints
{
    public static IEndpointRouteBuilder MapCourseEndpoints(this IEndpointRouteBuilder app)
    {
        var courses = app.MapGroup("/courses");

        // ST-003 Aktivacija predmeta. Sme samo Administrator.
        courses.MapGet("", async (
            string? query,
            SearchCoursesHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(query, cancellationToken);
            return Results.Ok(result);
        })
        .RequireRoles(UserRole.Administrator);

        // ST-003 Aktivacija predmeta. Sme samo Administrator.
        courses.MapGet("/{id:guid}", async (
            Guid id,
            GetCourseHandler handler,
            CancellationToken cancellationToken) =>
        {
            var course = await handler.HandleAsync(id, cancellationToken);
            return course is null
                ? Results.NotFound(new { error = "Predmet ne postoji." })
                : Results.Ok(course);
        })
        .RequireRoles(UserRole.Administrator);

        // ST-003 Aktivacija predmeta. Sme samo Administrator.
        courses.MapPost("/{id:guid}/activate", async (
            Guid id,
            ActivateCourseHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, cancellationToken);
            return result switch
            {
                ActivateCourseResult.NotFound =>
                    Results.NotFound(new { error = "Predmet ne postoji." }),
                _ => Results.Ok(new { id, isActive = true, result = result.ToString() })
            };
        })
        .RequireRoles(UserRole.Administrator);

        return app;
    }
}

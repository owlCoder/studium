using Api.Courses.Access;
using Application.Courses;
using Domain.Users;

namespace Api.Courses;

public static class CourseCreationEndpoints
{
    public static IEndpointRouteBuilder MapCourseCreationEndpoints(
        this IEndpointRouteBuilder app)
    {
        app.MapPost("/courses", CreateAsync)
            .RequireRoles(UserRole.Administrator);

        return app;
    }

    private static async Task<IResult> CreateAsync(
        CreateCourseRequest? request,
        CreateCourseHandler handler,
        CancellationToken cancellationToken)
    {
        var command = new CreateCourseCommand(
            request?.Code ?? string.Empty,
            request?.Name ?? string.Empty,
            request?.Description ?? string.Empty);

        var result = await handler.HandleAsync(
            command,
            cancellationToken);

        if (result.IsFailure)
        {
            return CourseCreationErrorResults.From(result.Error);
        }

        return Results.Created(
            $"/courses/{result.Value}",
            new
            {
                id = result.Value
            });
    }
}

public sealed record CreateCourseRequest(
    string? Code,
    string? Name,
    string? Description);

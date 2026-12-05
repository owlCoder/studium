using Application.Courses;

namespace Api.Courses;
/// HTTP endpointi ST-003 (pretraga i prikaz predmeta). Poslovna pravila su u slučajevima
/// upotrebe (Application); endpointi samo pozivaju handler i prevode ishod u HTTP odgovor.

public static class CourseEndpoints
{
    public static IEndpointRouteBuilder MapCourseEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/courses", SearchAsync);
        app.MapGet("/courses/{id:guid}", GetAsync);

        return app;
    }

    private static async Task<IResult> SearchAsync(
        string? query,
        SearchCoursesHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(query, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : CourseErrorResults.From(result.Error);
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        GetCourseHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(id, cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : CourseErrorResults.From(result.Error);
    }
}

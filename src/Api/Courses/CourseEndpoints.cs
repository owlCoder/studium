using Api.Access;
using Application.Access;
using Application.Courses;
using Domain.Users;

namespace Api.Courses;

public static class CourseEndpoints
{
    public static IEndpointRouteBuilder MapCourseEndpoints(this IEndpointRouteBuilder app)
    {
        var adminOnly = new[] { UserRole.Administrator };

        // ST-003 Aktivacija predmeta. Sme samo Administrator.
        app.MapGet("/courses", async (
            string? query,
            HttpContext httpContext,
            IRequestIdentityResolver identityResolver,
            AuthorizeRequestHandler authorization,
            SearchCoursesHandler handler,
            CancellationToken cancellationToken) =>
        {
            Guid? userId = await identityResolver.ResolveUserIdAsync(httpContext, cancellationToken);
            var decision = await authorization.HandleAsync(userId, adminOnly, cancellationToken);
            if (decision != AccessDecision.Allowed)
                return Results.StatusCode(StatusCodes.Status401Unauthorized);

            var courses = await handler.HandleAsync(query, cancellationToken);
            return Results.Ok(courses);
        });

        // ST-003 Aktivacija predmeta. Sme samo Administrator.
        app.MapGet("/courses/{id:guid}", async (
            Guid id,
            HttpContext httpContext,
            IRequestIdentityResolver identityResolver,
            AuthorizeRequestHandler authorization,
            GetCourseHandler handler,
            CancellationToken cancellationToken) =>
        {
            Guid? userId = await identityResolver.ResolveUserIdAsync(httpContext, cancellationToken);
            var decision = await authorization.HandleAsync(userId, adminOnly, cancellationToken);
            if (decision != AccessDecision.Allowed)
                return Results.StatusCode(StatusCodes.Status401Unauthorized);

            var course = await handler.HandleAsync(id, cancellationToken);
            return course is null
                ? Results.NotFound(new { error = "Predmet ne postoji." })
                : Results.Ok(course);
        });

        // ST-003 Aktivacija predmeta. Sme samo Administrator.
        // Tok: token -> korisnik (sesija) -> uloga (AuthorizeRequestHandler) -> slučaj upotrebe.
        app.MapPost("/courses/{id:guid}/activate", async (
            Guid id,
            HttpContext httpContext,
            IRequestIdentityResolver identityResolver,
            AuthorizeRequestHandler authorization,
            ActivateCourseHandler handler,
            CancellationToken cancellationToken) =>
        {
            Guid? userId = await identityResolver.ResolveUserIdAsync(httpContext, cancellationToken);
            var decision = await authorization.HandleAsync(userId, adminOnly, cancellationToken);

            if (decision == AccessDecision.Unauthenticated)
                return Results.Json(new { error = "Niste prijavljeni." },
                    statusCode: StatusCodes.Status401Unauthorized);

            if (decision == AccessDecision.Forbidden)
                return Results.Json(new { error = "Nemate pravo da aktivirate predmet." },
                    statusCode: StatusCodes.Status403Forbidden);

            var result = await handler.HandleAsync(id, cancellationToken);
            return result switch
            {
                ActivateCourseResult.NotFound =>
                    Results.NotFound(new { error = "Predmet ne postoji." }),
                _ => Results.Ok(new { id, isActive = true, result = result.ToString() })
            };
        });

        return app;
    }
}

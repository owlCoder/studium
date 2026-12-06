using System.Security.Claims;
using Application.CourseEnrollments;

namespace Api.CourseEnrollments;

/// <summary>
/// HTTP endpoint ST-006 za upis studenta na izvođenje predmeta.
/// Poslovna pravila su u slučaju upotrebe (<see cref="EnrollStudentHandler"/>);
/// endpoint samo čita identitet, poziva slučaj upotrebe i prevodi ishod u HTTP status.
/// </summary>
public static class EnrollmentEndpoints
{
    public static IEndpointRouteBuilder MapEnrollmentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/enrollments", EnrollStudentAsync)
            .RequireAuthorization();

        return app;
    }

    private static async Task<IResult> EnrollStudentAsync(
        EnrollStudentRequest request,
        ClaimsPrincipal user,
        EnrollStudentHandler handler,
        CancellationToken cancellationToken)
    {
        // Nastavnik se čita iz autentifikovanog korisnika, nikad iz tela zahteva.
        var teacherIdClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(teacherIdClaim, out var teacherId) || teacherId == Guid.Empty)
        {
            return Results.Unauthorized();
        }

        var command = new EnrollStudentCommand(teacherId, request.CourseExecutionId, request.StudentId);
        var result = await handler.HandleAsync(command, cancellationToken);

        if (result.IsSuccess)
        {
            return Results.Created($"/api/enrollments/{result.Value}", new { id = result.Value });
        }

        return result.Error switch
        {
            EnrollmentErrorCodes.NotAuthenticated => Results.Unauthorized(),
            EnrollmentErrorCodes.NotTeacherOfOffering => Results.Json(new { code = result.Error }, statusCode: StatusCodes.Status403Forbidden),
            EnrollmentErrorCodes.InvalidEnrollmentData => Results.BadRequest(new { code = result.Error }),
            EnrollmentErrorCodes.AlreadyActiveEnrollment => Results.Conflict(new { code = result.Error }),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }
}

/// <summary>Telo zahteva za upis (bez TeacherId; nastavnik dolazi iz prijave).</summary>
public sealed record EnrollStudentRequest(Guid CourseExecutionId, Guid StudentId);

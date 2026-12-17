using System.Security.Claims;
using System.Text.Json.Serialization;
using Api.Home;
using Api.Identity;
using Application.Assignments;
using Domain.Assignments;

namespace Api.Assignments;

public static class StudentAssignmentEndpoints
{
    public static void MapStudentAssignmentEndpoints(this IEndpointRouteBuilder app)
    {
        var routes = app.MapGroup("/api/student/izvodjenja/{offeringId:guid}/assignments")
            .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        routes.MapGet("", async (
            Guid offeringId, ClaimsPrincipal user, HttpContext http,
            GetStudentAssignmentsHandler handler, CancellationToken cancellationToken) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            if (!user.TryGetSessionUserId(out var studentId))
                return Results.Unauthorized();

            var assignments = await handler.ListAsync(studentId, offeringId, cancellationToken);
            return assignments is null ? Results.NotFound() : Results.Ok(assignments.Select(ToResponse));
        });

        routes.MapGet("/{assignmentId:guid}", async (
            Guid offeringId, Guid assignmentId, ClaimsPrincipal user, HttpContext http,
            GetStudentAssignmentsHandler handler, CancellationToken cancellationToken) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            if (!user.TryGetSessionUserId(out var studentId))
                return Results.Unauthorized();

            var assignment = await handler.GetAsync(studentId, offeringId, assignmentId, cancellationToken);
            return assignment is null ? Results.NotFound() : Results.Ok(ToResponse(assignment));
        });
    }

    private static AssignmentResponse ToResponse(StudentAssignmentDto assignment) =>
        new(assignment.Id, assignment.Title, assignment.Description,
            assignment.Instructions, assignment.Deadline, assignment.Status, assignment.DescriptionEditedAt);

    private sealed record AssignmentResponse(
        Guid Id,
        string Title,
        string? Description,
        string? Instructions,
        DateTimeOffset? Deadline,
        [property: JsonConverter(typeof(JsonStringEnumConverter<AssignmentStatus>))] AssignmentStatus Status,
        DateTimeOffset? DescriptionEditedAt);
}

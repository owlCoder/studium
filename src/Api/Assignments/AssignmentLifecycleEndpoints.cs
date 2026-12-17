using System.Text.Json.Serialization;
using Api.Home;
using Application.Assignments;
using Domain.Results;

namespace Api.Assignments;

public static class AssignmentLifecycleEndpoints
{
    public static void MapAssignmentLifecycleEndpoints(this IEndpointRouteBuilder app)
    {
        var routes = app.MapGroup("/api/assignments/{assignmentId:guid}")
            .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        routes.MapPost("/publish", async (Guid assignmentId, PublishAssignmentHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(assignmentId, cancellationToken);
            if (result.IsUnavailable)
                return Results.NotFound();

            return result.IsSuccess ? Results.NoContent() : Results.BadRequest(new { message = result.Error });
        });
        routes.MapPost("/close", async (Guid assignmentId, UpdateAssignmentLifecycleHandler handler,
            CancellationToken cancellationToken) =>
            ToResponse(await handler.CloseAsync(assignmentId, cancellationToken)));
        routes.MapPatch("/description", async (Guid assignmentId, ChangeDescriptionRequest request,
            UpdateAssignmentLifecycleHandler handler, CancellationToken cancellationToken) =>
            ToResponse(await handler.ChangeDescriptionAsync(assignmentId, request.Description, cancellationToken)));
    }

    private static IResult ToResponse(Result result)
    {
        if (result.IsSuccess)
            return Results.NoContent();

        return result.Error.Code == "AssignmentUnavailable"
            ? Results.NotFound()
            : Results.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record ChangeDescriptionRequest([property: JsonRequired] string? Description);
}

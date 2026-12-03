using Application.Assignments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Authorize]
[ApiController]
[Route("api/offerings/{offeringId}/assignments")]
public sealed class AssignmentsController : ControllerBase
{
    private readonly CreateAssignmentHandler _handler;

    public AssignmentsController(CreateAssignmentHandler handler)
    {
        _handler = handler;
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        Guid offeringId, CreateAssignmentRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateAssignmentCommand(
            offeringId, request.Title, request.Description, request.Instructions, request.Deadline);

        var result = await _handler.HandleAsync(command, cancellationToken);
        if (result.IsSuccess)
            return StatusCode(StatusCodes.Status201Created, new { assignmentId = result.Value });

        var body = new { message = result.Error.Message };
        return result.Error.Code switch
        {
            "MissingCommand" => BadRequest(body),
            "InvalidCourseOfferingId" => InvalidField("Izvodjenje predmeta je obavezno.", nameof(command.CourseOfferingId)),
            "MissingAssignmentTitle" => InvalidField(body.message, nameof(command.Title)),
            "AssignmentCreationForbidden" => StatusCode(StatusCodes.Status403Forbidden, body),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    private IActionResult InvalidField(string message, string field) =>
        BadRequest(new { message = $"{message} (Parameter '{field}')" });

    public sealed record CreateAssignmentRequest(
        string? Title, string? Description, string? Instructions, DateTimeOffset? Deadline);
}

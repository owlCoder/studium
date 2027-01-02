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

    private readonly AssignmentDraftHandler _drafts;

    public AssignmentsController(CreateAssignmentHandler handler, AssignmentDraftHandler drafts)
    {
        _handler = handler;
        _drafts = drafts;
    }

    [HttpGet("{assignmentId:guid}/draft")]
    public async Task<IActionResult> GetDraft(Guid offeringId, Guid assignmentId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var result = await _drafts.GetAsync(offeringId, assignmentId, cancellationToken);
        return DraftResponse(result);
    }

    [HttpPut("{assignmentId:guid}/draft")]
    public async Task<IActionResult> UpdateDraft(Guid offeringId, Guid assignmentId,
        UpdateAssignmentDraftCommand command, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var result = await _drafts.UpdateAsync(offeringId, assignmentId, command, cancellationToken);
        return DraftResponse(result);
    }

    private IActionResult DraftResponse(Domain.Results.Result<AssignmentDraftDetails> result)
    {
        if (result.IsSuccess)
        {
            var draft = result.Value;
            return Ok(new { draft.Id, draft.CourseOfferingId, draft.Title, draft.Description,
                draft.Instructions, draft.Deadline, status = draft.Status.ToString() });
        }

        var body = new { message = result.Error.Message };
        return result.Error.Code switch
        {
            "AssignmentDraftNotFound" => NotFound(body),
            "MissingCommand" or "MissingAssignmentTitle" => BadRequest(body),
            "AssignmentDraftConflict" => Conflict(body),
            "AssignmentDraftCanceled" => StatusCode(499),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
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

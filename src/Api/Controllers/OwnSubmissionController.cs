using Application.Submissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Authorize]
[ApiController]
[Route("api/assignments/{assignmentId}/submissions/me")]
public sealed class OwnSubmissionController(GetOwnSubmissionHandler handler) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromRoute] Guid assignmentId)
    {
        var result = await handler.HandleAsync(assignmentId);
        if (!result.IsSuccess)
        {
            var body = new { message = result.Error.Message };
            return result.Error.Code switch
            {
                "InvalidAssignmentId" => BadRequest(body),
                "StudentIdentityRequired" => Unauthorized(),
                "SubmissionNotFound" => NotFound(body),
                _ => StatusCode(StatusCodes.Status500InternalServerError)
            };
        }

        var submission = result.Value;
        return Ok(new
        {
            submission.Text,
            submission.SubmittedAt,
            Attachments = submission.Attachments.Select(attachment => new
            {
                attachment.FileName,
                attachment.FileType,
                attachment.Size
            })
        });
    }
}

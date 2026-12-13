using Application.Submissions;
using Domain.Submissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Authorize]
[ApiController]
[Route("api/assignments/{assignmentId:guid}/submissions")]
public sealed class SubmissionsController(SubmitWorkHandler handler) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Submit(Guid assignmentId, SubmitWorkRequest request)
    {
        Response.Headers.CacheControl = "no-store";
        List<Attachment>? attachments = null;
        if (request.Attachments is not null)
        {
            attachments = new List<Attachment>();
            foreach (var file in request.Attachments)
            {
                if (file is null)
                    return BadRequest(new { code = "InvalidAttachment", message = "Prilog mora biti zadat." });

                var attachment = Attachment.Create(file.FileName, file.FileType, file.Size);
                if (!attachment.IsSuccess)
                    return BadRequest(new { code = attachment.Error.Code, message = attachment.Error.Message });

                attachments.Add(attachment.Value);
            }
        }

        // Autor dolazi iz postojećeg ICurrentUser, a vreme iz IClock.
        var result = await handler.HandleAsync(new SubmitWorkCommand(assignmentId, request.Text, attachments));
        if (result.Success)
            return StatusCode(StatusCodes.Status201Created, result.Confirmation);

        // Isti odgovor za nepostojeći/nedostupan zadatak i nacrt:
        // student ne saznaje da poznati ID pripada nacrtu.
        return result.ErrorCode switch
        {
            "StudentIdentityRequired" => Unauthorized(),
            "AssignmentNotFound" or "AssignmentNotOpen" or "NotActiveMember" =>
                NotFound(new { message = "Zadatak nije dostupan za predaju." }),
            "EmptySubmission" or "InvalidAssignmentId" or "InvalidAttachment" =>
                BadRequest(new { code = result.ErrorCode, message = "Podaci predaje nisu ispravni." }),
            "DeadlinePassed" => Conflict(new { code = result.ErrorCode, message = "Rok za predaju je istekao." }),
            "AssignmentDeadlineMissing" => Conflict(new { message = "Zadatak nije dostupan za predaju." }),
            "DuplicateSubmission" => Conflict(new { code = result.ErrorCode, message = "Važeća predaja već postoji." }),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    // Čuvaju se samo postojeći metapodaci priloga; upload sadržaja nije deo US-02.
    public sealed record SubmitWorkRequest(string? Text, List<AttachmentRequest?>? Attachments);
    public sealed record AttachmentRequest(string? FileName, string? FileType, long Size);
}

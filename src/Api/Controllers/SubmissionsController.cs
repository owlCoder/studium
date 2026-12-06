using Application.Submissions;
using Domain.Results;
using Domain.Submissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

/// <summary>
/// ST-012: predaja individualnog rada (POST) i zamena predatog rada (PUT).
/// Student se uvek uzima iz prijave, nikad iz zahteva.
/// </summary>
[Authorize]
[ApiController]
[Route("api/assignments/{assignmentId}/submissions")]
public class SubmissionsController : ControllerBase
{
    private readonly SubmitWorkHandler _submitHandler;
    private readonly ReplaceSubmissionHandler _replaceHandler;

    public SubmissionsController(SubmitWorkHandler submitHandler, ReplaceSubmissionHandler replaceHandler)
    {
        _submitHandler = submitHandler;
        _replaceHandler = replaceHandler;
    }

    // Predaja rada.
    [HttpPost]
    public async Task<IActionResult> Submit(Guid assignmentId, SubmissionRequest request)
    {
        // 1. Pravimo priloge iz zahteva. Ako je neki prilog neispravan, odbijamo zahtev.
        Result<List<Attachment>> attachments = ReadAttachments(request);
        if (!attachments.IsSuccess)
        {
            return BadRequest(new { code = attachments.Error.Code });
        }

        // 2. Handler radi sve provere i čuva predaju.
        var command = new SubmitWorkCommand(assignmentId, request.Text, attachments.Value);
        SubmitWorkResult result = await _submitHandler.HandleAsync(command);
        if (!result.Success)
        {
            return ToError(result.ErrorCode);
        }

        // 3. Vraćamo potvrdu sa brojem predaje i vremenom.
        return StatusCode(StatusCodes.Status201Created, result.Confirmation);
    }

    // Zamena predatog rada.
    [HttpPut("me")]
    public async Task<IActionResult> Replace(Guid assignmentId, SubmissionRequest request)
    {
        // 1. Pravimo priloge iz zahteva. Ako je neki prilog neispravan, odbijamo zahtev.
        Result<List<Attachment>> attachments = ReadAttachments(request);
        if (!attachments.IsSuccess)
        {
            return BadRequest(new { code = attachments.Error.Code });
        }

        // 2. Handler radi sve provere i menja važeću predaju.
        var command = new SubmitWorkCommand(assignmentId, request.Text, attachments.Value);
        SubmitWorkResult result = await _replaceHandler.HandleAsync(command);
        if (!result.Success)
        {
            return ToError(result.ErrorCode);
        }

        // 3. Vraćamo potvrdu nove verzije.
        return Ok(result.Confirmation);
    }

    // Pravi listu priloga iz zahteva.
    private static Result<List<Attachment>> ReadAttachments(SubmissionRequest request)
    {
        var attachments = new List<Attachment>();

        // Prilozi nisu obavezni, student može da preda samo tekst.
        if (request.Attachments == null)
        {
            return Result<List<Attachment>>.Success(attachments);
        }

        foreach (AttachmentRequest item in request.Attachments)
        {
            if (item == null)
            {
                return Result<List<Attachment>>.Failure(new Error("InvalidAttachment", "Prilog mora biti zadat."));
            }

            Result<Attachment> created = Attachment.Create(item.FileName, item.FileType, item.Size);
            if (!created.IsSuccess)
            {
                return Result<List<Attachment>>.Failure(created.Error);
            }

            attachments.Add(created.Value);
        }

        return Result<List<Attachment>>.Success(attachments);
    }

    // Kod greške iz handlera pretvaramo u HTTP odgovor.
    private IActionResult ToError(string? errorCode)
    {
        var body = new { code = errorCode };

        // Nema prijavljenog studenta.
        if (errorCode == "StudentIdentityRequired")
        {
            return Unauthorized();
        }

        // Student nije aktivan član predmeta.
        if (errorCode == "NotActiveMember")
        {
            return StatusCode(StatusCodes.Status403Forbidden, body);
        }

        // Zadatak ne postoji ili student nema predaju koju bi zamenio.
        if (errorCode == "AssignmentNotFound" || errorCode == "SubmissionNotFound")
        {
            return NotFound(body);
        }

        // Prazna predaja.
        if (errorCode == "EmptySubmission")
        {
            return BadRequest(body);
        }

        // Zadatak nije otvoren, zatvoren je, rok je istekao, ili predaja više nije važeća.
        if (errorCode == "AssignmentNotOpen" || errorCode == "AssignmentClosed" || errorCode == "DeadlinePassed"
            || errorCode == "DuplicateSubmission" || errorCode == "SubmissionNotCurrent")
        {
            return Conflict(body);
        }

        return StatusCode(StatusCodes.Status500InternalServerError);
    }
}

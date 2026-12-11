using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Application.Services;
using Domain.Enrollments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Authorize]
[ApiController]
[Route("api/offerings/{offeringId}/enrollments")]
public class EnrollmentsController : ControllerBase
{
    private readonly EnrollmentService _service;

    public EnrollmentsController(EnrollmentService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetEnrollments(Guid offeringId)
    {
        if (!TryGetTeacherId(out var teacherId))
        {
            return Unauthorized(new { message = EnrollmentServiceErrors.NotAuthenticated });
        }

        var result = await _service.GetEnrollmentsAsync(offeringId, teacherId);
        if (result.IsFailure)
        {
            return ToErrorResponse(result.Error);
        }

        return Ok(result.Value);
    }

    [HttpPatch("{enrollmentId}/terminate")]
    public async Task<IActionResult> TerminateEnrollment(Guid offeringId, Guid enrollmentId)
    {
        if (!TryGetTeacherId(out var teacherId))
        {
            return Unauthorized(new { message = EnrollmentServiceErrors.NotAuthenticated });
        }

        var result = await _service.TerminateAsync(offeringId, enrollmentId, teacherId);
        if (result.IsFailure)
        {
            return ToErrorResponse(result.Error);
        }

        return NoContent();
    }

    private IActionResult ToErrorResponse(string error)
    {
        var body = new { message = error };

        return error switch
        {
            EnrollmentServiceErrors.NotAuthenticated => Unauthorized(body),
            EnrollmentServiceErrors.NotTeacherOfOffering => StatusCode(403, body),
            EnrollmentServiceErrors.EnrollmentNotFound => NotFound(body),
            EnrollmentErrors.AlreadyEnded => Conflict(body),
            _ => BadRequest(body)
        };
    }

    private bool TryGetTeacherId(out Guid teacherId)
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out teacherId) && teacherId != Guid.Empty;
    }
}

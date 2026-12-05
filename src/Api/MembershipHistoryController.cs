using Application.Groups;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/Groups")]
[Authorize(Policy = "GroupOwnerPolicy")]
public class MembershipHistoryController : GroupControllerBase
{
    private readonly GetStudentMembershipHistoryHandler _handler;

    public MembershipHistoryController(GetStudentMembershipHistoryHandler handler)
    {
        _handler = handler;
    }

    [HttpGet("students/{studentId:guid}/memberships")]
    public async Task<IActionResult> GetHistory(
        Guid studentId,
        CancellationToken cancellationToken)
    {
        if (!GroupAccess.CanViewStudent(User, studentId))
            return Forbid();

        return await RunAsync(async () =>
            Ok(await _handler.HandleAsync(studentId, cancellationToken)));
    }
}
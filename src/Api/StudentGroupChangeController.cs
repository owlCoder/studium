using Application.Groups;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;


[ApiController]
[Route("api/Groups")]
[Authorize(Policy = "GroupOwnerPolicy")]
public class StudentGroupChangeController : GroupControllerBase
{
    private readonly MoveStudentToGroupHandler _handler;

    public StudentGroupChangeController(MoveStudentToGroupHandler handler)
    {
        _handler = handler;
    }

    
    [HttpPost("students/{studentId:guid}/move")]
    public async Task<IActionResult> MoveStudent(
        Guid studentId,
        [FromBody] MoveStudentRequest request,
        CancellationToken cancellationToken)
    {
        if (!GroupAccess.CanManageGroup(User, request.FromGroupId) ||
            !GroupAccess.CanManageGroup(User, request.ToGroupId))
            return Forbid();

        return await RunAsync(async () =>
        {
            await _handler.Handle(
                new MoveStudentToGroupCommand(studentId, request.FromGroupId, request.ToGroupId, request.EffectiveDate),
                cancellationToken);

            return Ok(new { Message = "Student je uspešno prebačen u novu grupu." });
        });
    }
}
public record MoveStudentRequest(Guid FromGroupId, Guid ToGroupId, DateTime EffectiveDate);
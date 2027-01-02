using Application.Groups;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/Groups")]
[Authorize(Policy = "GroupOwnerPolicy")]
public class GroupManagementController : GroupControllerBase
{
    private readonly UpdateGroupHandler _updateHandler;
    private readonly DeleteGroupHandler _deleteHandler;

    public GroupManagementController(
        UpdateGroupHandler updateHandler,
        DeleteGroupHandler deleteHandler)
    {
        _updateHandler = updateHandler;
        _deleteHandler = deleteHandler;
    }

    [HttpPut("{groupId:guid}")]
    public async Task<IActionResult> UpdateGroup(
        Guid groupId,
        [FromBody] UpdateGroupRequest request,
        CancellationToken cancellationToken)
    {
        if (!GroupAccess.CanManageGroup(User, groupId))
            return Forbid();

        var result = await _updateHandler.Handle(
            new UpdateGroupCommand(groupId, request.Name),
            cancellationToken);

        if (!result.IsSuccess)
            return Failure(result.Error);

        var group = result.Value;
        return Ok(new GroupResponse(group.Id, group.Name, group.Type.ToString(), group.CourseId));
    }

    [HttpDelete("{groupId:guid}")]
    public async Task<IActionResult> DeleteGroup(
        Guid groupId,
        CancellationToken cancellationToken)
    {
        if (!GroupAccess.CanManageGroup(User, groupId))
            return Forbid();

        var result = await _deleteHandler.Handle(new DeleteGroupCommand(groupId), cancellationToken);

        if (!result.IsSuccess)
            return Failure(result.Error);

        return Ok(new { Message = "Grupa je uspešno obrisana." });
    }
}

public record UpdateGroupRequest(string Name);

public record GroupResponse(Guid Id, string Name, string Type, Guid CourseId);

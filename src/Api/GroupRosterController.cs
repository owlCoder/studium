using Application.Groups;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

/// <summary>Priča KG: pregled spiskova studenata po grupama.</summary>
[ApiController]
[Route("api/Groups")]
[Authorize(Policy = "GroupOwnerPolicy")]
public class GroupRosterController : GroupControllerBase
{
    private readonly GetGroupRosterHandler _handler;

    public GroupRosterController(GetGroupRosterHandler handler)
    {
        _handler = handler;
    }

    /// <summary>Spisak studenata jedne grupe. <c>activeOnly=true</c> izostavlja završena članstva.</summary>
    [HttpGet("{groupId:guid}/students")]
    public async Task<IActionResult> GetRoster(
        Guid groupId,
        [FromQuery] bool activeOnly,
        CancellationToken cancellationToken)
    {
        if (!GroupAccess.CanManageGroup(User, groupId))
            return Forbid();

        var result = await _handler.HandleAsync(groupId, activeOnly, cancellationToken);

        if (!result.IsSuccess)
            return Failure(result.Error);

        return Ok(result.Value);
    }

    /// <summary>
    /// Spiskovi svih grupa jednog izvođenja. Korisnik vidi samo grupe kojima sme da upravlja
    /// (administrator sve, ostali samo grupu iz svog claim-a).
    /// </summary>
    [HttpGet("courses/{courseId:guid}/students")]
    public async Task<IActionResult> GetRostersByCourse(
        Guid courseId,
        [FromQuery] bool activeOnly,
        CancellationToken cancellationToken)
    {
        var result = await _handler.HandleByCourseAsync(courseId, activeOnly, cancellationToken);

        if (!result.IsSuccess)
            return Failure(result.Error);

        var visible = result.Value
            .Where(roster => GroupAccess.CanManageGroup(User, roster.GroupId))
            .ToList();

        return Ok(visible);
    }
}

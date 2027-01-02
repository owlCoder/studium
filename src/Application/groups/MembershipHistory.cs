using Domain.Results;
using GroupErrors = Domain.Entities.GroupErrors;

namespace Application.Groups;

public class GetStudentMembershipHistoryHandler
{
    private readonly IGroupMembershipRepository _memberships;

    public GetStudentMembershipHistoryHandler(IGroupMembershipRepository memberships)
    {
        _memberships = memberships;
    }

    public async Task<Result<IReadOnlyList<GroupMembershipInfo>>> HandleAsync(
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        if (studentId == Guid.Empty)
        {
            return Result<IReadOnlyList<GroupMembershipInfo>>.Failure(
                GroupErrors.Invalid("ID studenta ne moze biti prazan!"));
        }

        var all = await _memberships.GetByStudentIdAsync(studentId, cancellationToken);

        var history = all
            .OrderBy(m => m.StartDate)
            .ThenBy(m => m.EndDate ?? DateTime.MaxValue)
            .Select(GroupMembershipInfo.From)
            .ToList();

        return Result<IReadOnlyList<GroupMembershipInfo>>.Success(history);
    }
}

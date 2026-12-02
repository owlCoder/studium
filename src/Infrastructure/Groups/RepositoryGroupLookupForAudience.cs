using Application;
using Application.ContentAudience;

namespace Infrastructure.Groups;

public sealed class RepositoryGroupLookupForAudience : IGroupLookupForAudience
{
    private readonly IGroupRepository _groupRepository;

    public RepositoryGroupLookupForAudience(IGroupRepository groupRepository)
    {
        _groupRepository = groupRepository ?? throw new ArgumentNullException(nameof(groupRepository));
    }

    public async Task<bool> AllGroupsBelongToCourseExecutionAsync(
        List<Guid> groupIds,
        Guid courseExecutionId,
        CancellationToken cancellationToken)
    {
        if (groupIds == null || groupIds.Count == 0 || courseExecutionId == Guid.Empty)
        {
            return false;
        }

        foreach (var groupId in groupIds.Distinct())
        {
            var group = await _groupRepository.GetByIdAsync(groupId, cancellationToken);

            if (group == null || group.CourseId != courseExecutionId)
            {
                return false;
            }
        }

        return true;
    }
}
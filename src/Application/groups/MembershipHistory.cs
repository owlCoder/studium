namespace Application.Groups;

public class GetStudentMembershipHistoryHandler
{
    private readonly IGroupMembershipRepository _memberships;

    public GetStudentMembershipHistoryHandler(IGroupMembershipRepository memberships)
    {
        _memberships = memberships ?? throw new ArgumentNullException(nameof(memberships));
    }

    public async Task<IReadOnlyList<GroupMembershipInfo>> HandleAsync(
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        if (studentId == Guid.Empty) throw new ArgumentException("ID studenta ne moze biti prazan!");

        var all = await _memberships.GetByStudentIdAsync(studentId, cancellationToken);

        return all
            .OrderBy(m => m.StartDate)
            .ThenBy(m => m.EndDate ?? DateTime.MaxValue)
            .Select(GroupMembershipInfo.From)
            .ToList();
    }
}
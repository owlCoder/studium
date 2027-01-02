namespace Application.Groups;

public record GroupMembershipInfo(
    Guid MembershipId,
    Guid GroupId,
    Guid StudentId,
    DateTime StartDate,
    DateTime? EndDate,
    bool IsActive)
{
    public static GroupMembershipInfo From(Domain.Entities.GroupMembership membership)
    {
        return new GroupMembershipInfo(
            membership.Id,
            membership.GroupId,
            membership.StudentId,
            membership.StartDate,
            membership.EndDate,
            membership.IsActive);
    }
}
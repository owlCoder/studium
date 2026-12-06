using Application.Access;
using Application.Submissions;

namespace Infrastructure.Submissions;

/// <summary>
/// Adapter za predaju rada (ST-012).
/// Članstvo čita iz evidencije članstava (IMembershipReader), koja koristi upise iz ST-006.
/// </summary>
public class MembershipEnrollmentChecker : IEnrollmentChecker
{
    private readonly IMembershipReader _memberships;

    public MembershipEnrollmentChecker(IMembershipReader memberships)
    {
        _memberships = memberships;
    }

    public Task<bool> IsActiveMemberAsync(Guid studentId, Guid offeringId)
    {
        return _memberships.IsActiveStudentAsync(studentId, offeringId);
    }
}

using Application.Enrollments;
using Application.Submissions;

namespace Infrastructure.Submissions;

// Isti izvor aktivnog članstva kao u studentskoj listi US-08.
public sealed class AssignmentEnrollmentChecker(IStudentOfferingsReader memberships) : IEnrollmentChecker
{
    public async Task<bool> IsActiveMemberAsync(Guid studentId, Guid offeringId)
    {
        if (studentId == Guid.Empty || offeringId == Guid.Empty)
            return false;

        var offerings = await memberships.ListActiveForStudentAsync(studentId);
        return offerings.Any(offering => offering.OfferingId == offeringId);
    }
}

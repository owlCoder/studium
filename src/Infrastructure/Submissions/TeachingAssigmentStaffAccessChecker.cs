using Application.Engagements;
using Application.Submissions;
using Domain.Staff;

namespace Infrastructure.Submissions;

public sealed class TeachingAssignmentStaffAccessChecker : IStaffAccessChecker
{
    private readonly IStaffOfferingsReader _staffOfferingsReader;

    public TeachingAssignmentStaffAccessChecker(IStaffOfferingsReader staffOfferingsReader)
    {
        _staffOfferingsReader = staffOfferingsReader ?? throw new ArgumentNullException(nameof(staffOfferingsReader));
    }

    public bool IsStaffAssignedToCourse(Guid staffId, Guid courseId)
    {
        if (staffId == Guid.Empty || courseId == Guid.Empty)
            return false;

        var offerings = _staffOfferingsReader.ListActiveForUserAsync(staffId).GetAwaiter().GetResult();

        return offerings.Any(o =>
            o.OfferingId == courseId &&
            o.Role is Responsibility.ResponsibleTeacher or Responsibility.Teacher or Responsibility.Assistant);
    }
}
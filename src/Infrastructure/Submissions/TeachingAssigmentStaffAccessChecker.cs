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

    public async Task<bool> IsStaffAssignedToOfferingAsync(
        Guid staffId,
        Guid offeringId,
        CancellationToken cancellationToken = default)
    {
        if (staffId == Guid.Empty || offeringId == Guid.Empty)
            return false;

        var offerings = await _staffOfferingsReader.ListActiveForUserAsync(staffId, cancellationToken);

        return offerings.Any(o =>
            o.OfferingId == offeringId &&
            o.Role is Responsibility.ResponsibleTeacher or Responsibility.Teacher or Responsibility.Assistant);
    }
}
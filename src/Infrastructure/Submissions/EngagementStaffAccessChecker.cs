using Application.Engagements;
using Application.Submissions;
using Domain.Staff;

namespace Infrastructure.Submissions;

/// <summary>
/// ST-013: pravo na pregled predaja čita se iz evidencije angažovanja (ST-005, US-7.2),
/// umesto iz sopstvene liste nastavnika. Odgovorni nastavnik, nastavnik i asistent
/// su nastavno osoblje; uklonjeno angažovanje i drugo izvođenje ne daju pristup.
/// </summary>
public sealed class EngagementStaffAccessChecker : IStaffAccessChecker
{
    private readonly IStaffOfferingsReader _engagements;

    public EngagementStaffAccessChecker(IStaffOfferingsReader engagements)
    {
        _engagements = engagements ?? throw new ArgumentNullException(nameof(engagements));
    }

    public async Task<bool> IsStaffAssignedToCourseAsync(Guid staffId, Guid courseId)
    {
        if (staffId == Guid.Empty || courseId == Guid.Empty)
            return false;

        var offerings = await _engagements.ListActiveForUserAsync(staffId);
        return offerings.Any(o => o.OfferingId == courseId && o.Role != Responsibility.Unknown);
    }
}

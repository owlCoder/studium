using Application.Engagements;
using Application.TeachingSessions;
using Domain.Staff;

namespace Infrastructure.TeachingSessions;

/// <summary>
/// Angažovanja na izvođenjima čita preko <see cref="IStaffOfferingsReader"/> (US-7.2, tim ST-007),
/// bez menjanja njihovog ugovora. Taj port vraća samo aktivna angažovanja, pa korisnik
/// uklonjen sa izvođenja više nema pristup terminima i prisustvu tog izvođenja.
/// </summary>
public sealed class StaffOfferingsTeachingAccess : ITeachingStaffAccess
{
    private readonly IStaffOfferingsReader _staffOfferings;

    public StaffOfferingsTeachingAccess(IStaffOfferingsReader staffOfferings)
    {
        ArgumentNullException.ThrowIfNull(staffOfferings);
        _staffOfferings = staffOfferings;
    }

    public async Task<bool> TeachesOfferingAsync(
        Guid userId,
        Guid offeringId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || offeringId == Guid.Empty)
            return false;

        var offerings = await _staffOfferings.ListActiveForUserAsync(userId, cancellationToken);

        return offerings.Any(offering =>
            offering.OfferingId == offeringId &&
            (offering.Role is Responsibility.ResponsibleTeacher
                or Responsibility.Teacher
                or Responsibility.Assistant));
    }
}

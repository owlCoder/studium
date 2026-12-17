using Application.Access;

namespace Application.Submissions;

/// <summary>
/// Pravo uvida u predaju: student samo u svoju, nastavno osoblje samo ako je prijavljeni
/// korisnik angažovan na izvođenju kome predaja pripada. Identitet osoblja je uvek
/// <c>currentUserId</c> iz sesije, nikad zaseban ID iz zahteva.
/// </summary>
public sealed class SubmissionAccessPolicy
{
    private readonly IStaffAccessChecker _staffAccessChecker;

    public SubmissionAccessPolicy(IStaffAccessChecker staffAccessChecker)
    {
        _staffAccessChecker = staffAccessChecker ?? throw new ArgumentNullException(nameof(staffAccessChecker));
    }

    public async Task EnsureCanOpenSubmissionAsync(
        UserContext currentUser,
        Guid submissionOwnerId,
        Guid offeringId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(currentUser);

        if (currentUser.Role == UserRole.Student && currentUser.UserId == submissionOwnerId)
        {
            return;
        }

        if (IsTeachingStaff(currentUser.Role) &&
            await _staffAccessChecker.IsStaffAssignedToOfferingAsync(currentUser.UserId, offeringId, cancellationToken))
        {
            return;
        }

        throw new UnauthorizedAccessException("Pristup odbijen: Nemate pravo da vidite ovu predaju.");
    }

    public async Task EnsureCanViewOverviewAsync(
        UserContext currentUser,
        Guid offeringId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(currentUser);

        if (!IsTeachingStaff(currentUser.Role))
        {
            throw new UnauthorizedAccessException("Pristup odbijen: Spisak i brojače može da vidi samo nastavno osoblje.");
        }

        if (!await _staffAccessChecker.IsStaffAssignedToOfferingAsync(currentUser.UserId, offeringId, cancellationToken))
        {
            throw new UnauthorizedAccessException("Pristup odbijen: Nastavnik nije angažovan na predmetu.");
        }
    }

    private static bool IsTeachingStaff(UserRole role) =>
        role is UserRole.Teacher or UserRole.Assistant;
}
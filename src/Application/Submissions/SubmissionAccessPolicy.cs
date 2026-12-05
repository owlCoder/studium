namespace Application.Submissions;

/// <summary>
/// Pravo uvida u predaju: student samo u svoju, nastavno osoblje samo ako je prijavljeni
/// korisnik angažovan na izvođenju kome predaja pripada. Identitet osoblja je uvek
/// <c>currentUserId</c> iz sesije, nikad zaseban ID iz zahteva.
/// </summary>
public class SubmissionAccessPolicy
{
    private readonly IStaffAccessChecker _staffAccessChecker;

    public SubmissionAccessPolicy(IStaffAccessChecker staffAccessChecker)
    {
        _staffAccessChecker = staffAccessChecker ?? throw new ArgumentNullException(nameof(staffAccessChecker));
    }

    public async Task EnsureAccessAsync(Guid currentUserId, bool isStudent, Guid submissionOwnerId, Guid offeringId)
    {
        // Dozvoljeno studentu koji je vlasnik rada
        if (isStudent && currentUserId == submissionOwnerId)
            return;

        // Dozvoljeno prijavljenom korisniku koji je angažovan na izvođenju predaje
        if (!isStudent && await _staffAccessChecker.IsStaffAssignedToOfferingAsync(currentUserId, offeringId))
            return;

        throw new UnauthorizedAccessException("Pristup odbijen: Nemate pravo da vidite ovu predaju.");
    }
}

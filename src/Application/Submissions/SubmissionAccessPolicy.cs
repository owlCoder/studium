using Application.Access;

namespace Application.Submissions;

public sealed class SubmissionAccessPolicy
{
    private readonly IStaffAccessChecker _staffAccessChecker;

    public SubmissionAccessPolicy(IStaffAccessChecker staffAccessChecker)
    {
        _staffAccessChecker = staffAccessChecker ?? throw new ArgumentNullException(nameof(staffAccessChecker));
    }

    public void EnsureCanOpenSubmission(UserContext currentUser, Guid submissionOwnerId, Guid offeringId)
    {
        ArgumentNullException.ThrowIfNull(currentUser);

        if (currentUser.Role == UserRole.Student && currentUser.UserId == submissionOwnerId)
            return;

        if (IsTeachingStaff(currentUser.Role) && _staffAccessChecker.IsStaffAssignedToCourse(currentUser.UserId, offeringId))
            return;

        throw new UnauthorizedAccessException("Pristup odbijen: Nemate pravo da vidite ovu predaju.");
    }

    public void EnsureCanViewOverview(UserContext currentUser, Guid offeringId)
    {
        ArgumentNullException.ThrowIfNull(currentUser);

        if (!IsTeachingStaff(currentUser.Role))
            throw new UnauthorizedAccessException("Pristup odbijen: Spisak i brojače može da vidi samo nastavno osoblje.");

        if (!_staffAccessChecker.IsStaffAssignedToCourse(currentUser.UserId, offeringId))
            throw new UnauthorizedAccessException("Pristup odbijen: Nastavnik nije angažovan na predmetu.");
    }

    public void EnsureAccess(Guid currentUserId, bool isStudent, Guid submissionOwnerId, Guid staffId, Guid courseId)
    {
        var role = isStudent ? UserRole.Student : UserRole.Teacher;
        var effectiveUserId = isStudent ? currentUserId : staffId;
        EnsureCanOpenSubmission(new UserContext(effectiveUserId, role), submissionOwnerId, courseId);
    }

    private static bool IsTeachingStaff(UserRole role) =>
        role is UserRole.Teacher or UserRole.Assistant;
}
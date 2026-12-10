using Application.Access;
using Domain.Results;

namespace Application.Submissions;

/// <summary>
/// Pravo uvida u predaju: student samo u svoju, nastavno osoblje samo ako je prijavljeni
/// korisnik angažovan na izvođenju kome predaja pripada. Identitet osoblja je uvek
/// <c>currentUserId</c> iz sesije, nikad zaseban ID iz zahteva.
/// </summary>
public sealed class SubmissionAccessPolicy
{
    public static readonly Error UnauthenticatedError =
        new("Unauthenticated", "Korisnik nije prijavljen.");

    public static readonly Error AccessDeniedError =
        new("AccessDenied", "Pristup odbijen: Nemate pravo da vidite ovu predaju.");

    public static readonly Error StaffOnlyError =
        new("StaffOnly", "Pristup odbijen: Spisak i brojače može da vidi samo nastavno osoblje.");

    public static readonly Error NotAssignedToOfferingError =
        new("NotAssignedToOffering", "Pristup odbijen: Nastavnik nije angažovan na izvođenju predmeta.");

    private readonly IStaffAccessChecker _staffAccessChecker;

    public SubmissionAccessPolicy(IStaffAccessChecker staffAccessChecker)
    {
        _staffAccessChecker = staffAccessChecker ?? throw new ArgumentNullException(nameof(staffAccessChecker));
    }

    public async Task<Result> CheckCanOpenSubmissionAsync(
        UserContext? currentUser,
        Guid submissionOwnerId,
        Guid offeringId,
        CancellationToken cancellationToken = default)
    {
        if (currentUser is null || currentUser.UserId == Guid.Empty)
        {
            return Result.Failure(UnauthenticatedError);
        }

        if (currentUser.Role == UserRole.Student && currentUser.UserId == submissionOwnerId)
        {
            return Result.Success();
        }

        if (IsTeachingStaff(currentUser.Role) &&
            await _staffAccessChecker.IsStaffAssignedToOfferingAsync(currentUser.UserId, offeringId, cancellationToken))
        {
            return Result.Success();
        }

        return Result.Failure(AccessDeniedError);
    }

    public async Task<Result> CheckCanViewOverviewAsync(
        UserContext? currentUser,
        Guid offeringId,
        CancellationToken cancellationToken = default)
    {
        if (currentUser is null || currentUser.UserId == Guid.Empty)
        {
            return Result.Failure(UnauthenticatedError);
        }

        if (!IsTeachingStaff(currentUser.Role))
        {
            return Result.Failure(StaffOnlyError);
        }

        if (!await _staffAccessChecker.IsStaffAssignedToOfferingAsync(currentUser.UserId, offeringId, cancellationToken))
        {
            return Result.Failure(NotAssignedToOfferingError);
        }

        return Result.Success();
    }

    public async Task<bool> CanViewOverviewAsync(
    UserContext currentUser,
    Guid offeringId,
    CancellationToken cancellationToken = default) =>
    IsTeachingStaff(currentUser.Role) &&
    await _staffAccessChecker.IsStaffAssignedToOfferingAsync(
        currentUser.UserId, offeringId, cancellationToken);

    private static bool IsTeachingStaff(UserRole role) =>
        role is UserRole.Teacher or UserRole.Assistant;
}
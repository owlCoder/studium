using Application.Access;
using Application.Interfaces;

namespace Application.Assignments;

public sealed class AssignmentCreationAccess(
    UserContext? currentUser,
    IOfferingAccessReader offeringAccess) : IAssignmentCreationAccess
{
    public async Task<bool> CanCreateAsync(
        Guid courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested ||
            currentUser == null || currentUser.Role != UserRole.Teacher)
            return false;

        var isTeacherOfOffering = await offeringAccess.IsTeacherOfOfferingAsync(
            currentUser.UserId, courseOfferingId);

        return !cancellationToken.IsCancellationRequested && isTeacherOfOffering;
    }
}

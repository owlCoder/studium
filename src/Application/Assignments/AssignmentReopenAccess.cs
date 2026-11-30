using Application.Access;
using Application.Interfaces;

namespace Application.Assignments;

public sealed class AssignmentReopenAccess : IAssignmentReopenAccess
{
    private readonly UserContext? _currentUser;
    private readonly IOfferingAccessReader _offeringAccess;

    public AssignmentReopenAccess(
        UserContext? currentUser,
        IOfferingAccessReader offeringAccess)
    {
        _currentUser = currentUser;
        _offeringAccess = offeringAccess ?? throw new ArgumentNullException(nameof(offeringAccess));
    }

    public async Task<bool> CanReopenAsync(
        Guid courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_currentUser is null || _currentUser.Role is not (UserRole.Teacher or UserRole.Assistant))
            return false;

        var isStaffOfOffering = await _offeringAccess.IsTeacherOfOfferingAsync(
            _currentUser.UserId,
            courseOfferingId);

        cancellationToken.ThrowIfCancellationRequested();
        return isStaffOfOffering;
    }
}

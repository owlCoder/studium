using Application.Assignments;

namespace Api.Assignments;

internal sealed class AssignmentPublicationAccess(IAssignmentCreationAccess teacherAccess) : IAssignmentPublicationAccess
{
    public Task<bool> CanPublishAsync(Guid courseOfferingId, CancellationToken cancellationToken = default) =>
        teacherAccess.CanCreateAsync(courseOfferingId, cancellationToken);
}

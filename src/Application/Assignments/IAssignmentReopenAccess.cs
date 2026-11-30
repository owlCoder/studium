namespace Application.Assignments;

public interface IAssignmentReopenAccess
{
    Task<bool> CanReopenAsync(Guid courseOfferingId, CancellationToken cancellationToken = default);
}

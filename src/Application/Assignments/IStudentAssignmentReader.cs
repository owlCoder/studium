using Domain.Assignments;

namespace Application.Assignments;

public interface IStudentAssignmentReader
{
    Task<IReadOnlyList<Assignment>> ListForOfferingAsync(
        Guid offeringId, CancellationToken cancellationToken = default);
}

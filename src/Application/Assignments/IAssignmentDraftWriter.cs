
using Domain.Results;

namespace Application.Assignments;

public interface IAssignmentDraftWriter
{
    Task<Result> SaveAsync(
        Guid assignmentId,
        CreateAssignmentCommand? command,
        CancellationToken cancellationToken = default);
}

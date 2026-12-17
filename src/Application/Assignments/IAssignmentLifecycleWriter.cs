using Domain.Results;

namespace Application.Assignments;

public interface IAssignmentLifecycleWriter
{
    Task<Result> CloseAsync(Guid assignmentId);
    Task<Result> ChangeDescriptionAsync(Guid assignmentId, string? description, TimeProvider clock);
}

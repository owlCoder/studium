using Domain.Results;

namespace Application.Assignments;

public sealed class UpdateAssignmentLifecycleHandler(
    IAssignmentRepository repository,
    IAssignmentLifecycleWriter writer,
    IAssignmentCreationAccess teacherAccess,
    AssignmentDraftAccess staffAccess,
    TimeProvider clock)
{
    public Task<Result> CloseAsync(Guid id, CancellationToken cancellationToken) =>
        UpdateAsync(id, teacherAccess, () => writer.CloseAsync(id), cancellationToken);

    public Task<Result> ChangeDescriptionAsync(Guid id, string? description, CancellationToken cancellationToken) =>
        UpdateAsync(id, staffAccess, () => writer.ChangeDescriptionAsync(id, description, clock), cancellationToken);

    private async Task<Result> UpdateAsync(Guid id, IAssignmentCreationAccess access,
        Func<Task<Result>> update, CancellationToken cancellationToken)
    {
        var assignment = await repository.FindAsync(id, cancellationToken);
        if (assignment is null || !await access.CanCreateAsync(assignment.CourseOfferingId, cancellationToken))
            return Result.Failure(new("AssignmentUnavailable", "Zadatak nije dostupan."));

        cancellationToken.ThrowIfCancellationRequested();
        return await update();
    }
}

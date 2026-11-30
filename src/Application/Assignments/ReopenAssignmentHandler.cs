using Application.Submissions;
using Domain.Assignments;

namespace Application.Assignments;

public sealed class ReopenAssignmentHandler
{
    private readonly IAssignmentRepository _repository;
    private readonly IAssignmentReopenAccess _access;
    private readonly IClock _clock;

    public ReopenAssignmentHandler(
        IAssignmentRepository repository,
        IAssignmentReopenAccess access,
        IClock clock)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _access = access ?? throw new ArgumentNullException(nameof(access));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<ReopenAssignmentResult> HandleAsync(
        ReopenAssignmentCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var assignment = await _repository.FindAsync(command.AssignmentId, cancellationToken);
        if (assignment is null)
            return ReopenAssignmentResult.Failure("Zadatak ne postoji.", ReopenAssignmentErrorKind.NotFound);

        if (!await _access.CanReopenAsync(assignment.CourseOfferingId, cancellationToken))
        {
            return ReopenAssignmentResult.Failure(
                "Nemate pravo da ponovo otvorite prijem radova za zadatak na ovom izvođenju predmeta.",
                ReopenAssignmentErrorKind.Forbidden);
        }

        var wasClosed = assignment.Status == AssignmentStatus.Closed;
        var reopenError = assignment.Reopen(command.NewDeadline, _clock.UtcNow);
        if (reopenError is not null)
        {
            var errorKind = wasClosed
                ? ReopenAssignmentErrorKind.InvalidDeadline
                : ReopenAssignmentErrorKind.InvalidState;

            return ReopenAssignmentResult.Failure(reopenError, errorKind);
        }

        await _repository.SaveAsync(assignment, cancellationToken);

        return ReopenAssignmentResult.Success();
    }
}

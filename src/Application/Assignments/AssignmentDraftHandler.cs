using Domain.Assignments;
using Domain.Results;

namespace Application.Assignments;

public sealed class AssignmentDraftHandler(
    IAssignmentRepository repository,
    IAssignmentCreationAccess access,
    IAssignmentDraftEditor editor,
    TimeProvider? clock = null)
{
    private static readonly Error Canceled = new("AssignmentDraftCanceled", "Zahtev za nacrt je otkazan.");
    private static readonly Error NotFound = new("AssignmentDraftNotFound", "Nacrt nije dostupan.");

    public async Task<Result<AssignmentDraftDetails>> GetAsync(
        Guid offeringId, Guid assignmentId, CancellationToken cancellationToken = default)
    {
        var result = await FindAllowedAsync(offeringId, assignmentId, cancellationToken);
        return result.IsSuccess
            ? Result<AssignmentDraftDetails>.Success(AssignmentDraftDetails.From(result.Value))
            : Result<AssignmentDraftDetails>.Failure(result.Error);
    }

    public async Task<Result<AssignmentDraftDetails>> UpdateAsync(
        Guid offeringId, Guid assignmentId, UpdateAssignmentDraftCommand? command,
        CancellationToken cancellationToken = default)
    {
        var found = await FindAllowedAsync(offeringId, assignmentId, cancellationToken);
        if (!found.IsSuccess)
            return Result<AssignmentDraftDetails>.Failure(found.Error);
        if (command is null)
            return Result<AssignmentDraftDetails>.Failure(new("MissingCommand", "Podaci zadatka su obavezni."));

        // Pravimo novi objekat; sačuvani objekat se ne menja pre uspešnog upisa.
        var original = found.Value;
        var revised = original.ReviseDraft(command.Title, command.Description, command.Instructions,
            command.Deadline, (clock ?? TimeProvider.System).GetUtcNow());
        if (!revised.IsSuccess)
            return Result<AssignmentDraftDetails>.Failure(revised.Error);

        try
        {
            var saved = await editor.ReplaceAsync(original, revised.Value, cancellationToken);
            return saved.IsSuccess
                ? Result<AssignmentDraftDetails>.Success(AssignmentDraftDetails.From(revised.Value))
                : Result<AssignmentDraftDetails>.Failure(saved.Error);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return Result<AssignmentDraftDetails>.Failure(Canceled);
        }
    }

    private async Task<Result<Assignment>> FindAllowedAsync(
        Guid offeringId, Guid assignmentId, CancellationToken cancellationToken)
    {
        try
        {
            if (cancellationToken.IsCancellationRequested)
                return Result<Assignment>.Failure(Canceled);
            if (offeringId == Guid.Empty || assignmentId == Guid.Empty)
                return Result<Assignment>.Failure(NotFound);

            var assignment = await repository.FindAsync(assignmentId, cancellationToken);
            if (assignment is null || assignment.CourseOfferingId != offeringId)
                return Result<Assignment>.Failure(NotFound);

            // Ista prava kao pri kreiranju, proverena nad stvarno sačuvanim izvođenjem.
            var allowed = await access.CanCreateAsync(assignment.CourseOfferingId, cancellationToken);
            if (cancellationToken.IsCancellationRequested)
                return Result<Assignment>.Failure(Canceled);
            if (!allowed || assignment.Status != AssignmentStatus.Draft)
                return Result<Assignment>.Failure(NotFound);

            return Result<Assignment>.Success(assignment);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return Result<Assignment>.Failure(Canceled);
        }
    }
}

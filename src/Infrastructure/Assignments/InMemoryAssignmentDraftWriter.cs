using System.Collections.Concurrent;
using Application.Assignments;
using Domain.Assignments;
using Domain.Results;

namespace Infrastructure.Assignments;

public sealed class InMemoryAssignmentDraftWriter : IAssignmentDraftWriter, IAssignmentRepository,
    IAssignmentDraftEditor, IAssignmentPublicationWriter, IStudentAssignmentReader, IAssignmentLifecycleWriter
{
    private static readonly Error CreationCanceled =
        new("AssignmentCreationCanceled", "Kreiranje zadatka je otkazano.");

    private readonly ConcurrentDictionary<Guid, Assignment> _drafts = new();
    private readonly object _changeLock = new();

    public Task<Result> SaveAsync(
        Guid assignmentId,
        CreateAssignmentCommand? command,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(Result.Failure(CreationCanceled));

        if (command is null)
            return Task.FromResult(Result.Failure(new("MissingCommand", "Podaci zadatka su obavezni.")));

        var draft = Assignment.CreateDraft(
            assignmentId,
            command.CourseOfferingId,
            command.Title,
            command.Description,
            command.Instructions,
            command.Deadline);

        if (!draft.IsSuccess)
            return Task.FromResult(Result.Failure(draft.Error));

        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(Result.Failure(CreationCanceled));

        return Task.FromResult(_drafts.TryAdd(draft.Value.Id, draft.Value)
            ? Result.Success()
            : Result.Failure(new("DuplicateAssignment", "Zadatak sa tim identifikatorom već postoji.")));
    }

    public Assignment? FindById(Guid assignmentId) => _drafts.GetValueOrDefault(assignmentId);

    public Task<IReadOnlyList<Assignment>> ListForOfferingAsync(
        Guid offeringId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<Assignment> result = _drafts.Values
            .Where(assignment => assignment.CourseOfferingId == offeringId)
            .ToArray();
        return Task.FromResult(result);
    }

    public Task<Result> ReplaceAsync(Assignment expected, Assignment replacement,
        CancellationToken cancellationToken = default)
    {
        lock (_changeLock)
        {
            if (cancellationToken.IsCancellationRequested)
                return Task.FromResult(Result.Failure(new("AssignmentDraftCanceled", "Zahtev za nacrt je otkazan.")));

            if (expected.Id != replacement.Id || expected.CourseOfferingId != replacement.CourseOfferingId ||
                expected.Status != AssignmentStatus.Draft || replacement.Status != AssignmentStatus.Draft)
                return Task.FromResult(Result.Failure(new("AssignmentDraftConflict", "Nacrt je promenjen. Ponovo ga otvorite.")));

            return Task.FromResult(_drafts.TryUpdate(expected.Id, replacement, expected)
                ? Result.Success()
                : Result.Failure(new("AssignmentDraftConflict", "Nacrt je promenjen. Ponovo ga otvorite.")));
        }
    }

    public Task<PublishAssignmentResult> PublishAsync(Guid assignmentId,
        CancellationToken cancellationToken = default)
    {
        lock (_changeLock)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var assignment = FindById(assignmentId);
            if (assignment is null)
                return Task.FromResult(PublishAssignmentResult.Unavailable("Zadatak ne postoji."));

            // U memoriji je isti objekat: validacija i prelaz statusa su jedna
            // operacija, bez kasnijeg prepisivanja preko bezuslovnog SaveAsync.
            var error = assignment.Publish();
            return Task.FromResult(error is null
                ? PublishAssignmentResult.Success()
                : PublishAssignmentResult.Failure(error));
        }
    }

    public Task<Assignment?> FindAsync(
        Guid assignmentId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(FindById(assignmentId));
    }

    public Task<Result> CloseAsync(Guid assignmentId) =>
        UpdateAsync(assignmentId, assignment => assignment.Close());

    public Task<Result> ChangeDescriptionAsync(Guid assignmentId, string? description, TimeProvider clock) =>
        UpdateAsync(assignmentId, assignment =>
        {
            var now = clock.GetUtcNow();
            if (assignment.Status != AssignmentStatus.Draft)
                return assignment.ChangeDescription(description, now);

            if (string.Equals(assignment.Description, description, StringComparison.Ordinal))
                return Result.Success();

            var revised = assignment.ReviseDraft(assignment.Title, description,
                assignment.Instructions, assignment.Deadline, now);
            if (!revised.IsSuccess)
                return Result.Failure(revised.Error);

            _drafts[assignmentId] = revised.Value;
            return Result.Success();
        });

    private Task<Result> UpdateAsync(Guid assignmentId, Func<Assignment, Result> update)
    {
        lock (_changeLock)
        {
            var assignment = FindById(assignmentId);
            return Task.FromResult(assignment is null
                ? Result.Failure(new("AssignmentUnavailable", "Zadatak nije dostupan."))
                : update(assignment));
        }
    }

    public Task SaveAsync(
        Assignment assignment,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(assignment);

        _drafts[assignment.Id] = assignment;
        return Task.CompletedTask;
    }
}

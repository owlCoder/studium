using System.Collections.Concurrent;
using Application.Assignments;
using Domain.Assignments;
using Domain.Results;

namespace Infrastructure.Assignments;

public sealed class InMemoryAssignmentDraftWriter : IAssignmentDraftWriter, IAssignmentRepository
{
    private static readonly Error CreationCanceled =
        new("AssignmentCreationCanceled", "Kreiranje zadatka je otkazano.");

    private readonly ConcurrentDictionary<Guid, Assignment> _drafts = new();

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

    public Task<Assignment?> FindAsync(
        Guid assignmentId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(FindById(assignmentId));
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

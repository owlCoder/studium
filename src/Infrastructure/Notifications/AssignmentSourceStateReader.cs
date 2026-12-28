using Application.Access;
using Application.Assignments;
using Application.Notifications;
using Domain.Assignments;
using Domain.Notifications;

namespace Infrastructure.Notifications;

/// <summary>
/// Stanje izvora obaveštenja za zadatke čita iz pravih zadataka (ST-011) preko njihovog porta
/// IAssignmentRepository (ST-017, US-04). Ostale vrste izvora prepušta drugom čitaču.
/// </summary>
public sealed class AssignmentSourceStateReader : ISourceStateReader
{
    private readonly IAssignmentRepository _assignments;
    private readonly ISourceStateReader _otherSources;

    public AssignmentSourceStateReader(IAssignmentRepository assignments, ISourceStateReader otherSources)
    {
        _assignments = assignments;
        _otherSources = otherSources;
    }

    public async Task<SourceState?> GetAsync(
        SourceReference source,
        CancellationToken cancellationToken = default)
    {
        if (source is null)
            return null;

        // Materijali, obaveštenja i ostalo: pita se drugi čitač.
        if (source.Type != SourceType.Assignment)
            return await _otherSources.GetAsync(source, cancellationToken);

        var assignment = await _assignments.FindAsync(source.Id, cancellationToken);
        if (assignment is null)
            return null;

        // Samo objavljen zadatak je "objavljen"; sve ostalo se tretira kao nacrt, koji student ne vidi.
        var state = assignment.Status == AssignmentStatus.Published
            ? ContentState.Published
            : ContentState.Draft;

        return new SourceState(assignment.CourseOfferingId, state);
    }
}

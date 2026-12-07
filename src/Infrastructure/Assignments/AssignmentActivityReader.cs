using Application.Activities;
using Application.Assignments;
using Domain.Activities;
using Domain.Assignments;
using Infrastructure.Dashboard;

namespace Infrastructure.Assignments;

/// <summary>
/// ST-007 čita zadatke iz istog izvora kao ST-011/US-02.
/// Ostale vrste aktivnosti zadržavaju svoj postojeći izvor.
/// </summary>
public sealed class AssignmentActivityReader(
    IStudentAssignmentReader assignments,
    IActivityReader otherActivities) : IActivityReader
{
    public async Task<IReadOnlyList<Activity>> ListForOfferingAsync(
        Guid offeringId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var tasks = await assignments.ListForOfferingAsync(offeringId, cancellationToken);
        var others = await otherActivities.ListForOfferingAsync(offeringId, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        // Activity zahteva rok, pa nepotpunom nacrtu ne izmišljamo vrednost.
        // Nacrt sa rokom ostaje dostupan postojećoj proveri nastavničke veze;
        // studentski prikaz i pristup i dalje proveravaju IsPublished.
        return others.Where(activity => activity.OfferingId == offeringId &&
                activity.ActivityType != SupportedFeatures.Assignment)
            .Concat(tasks.Where(assignment => assignment.CourseOfferingId == offeringId &&
                    assignment.Deadline.HasValue)
                .Select(assignment => new Activity(assignment.Id, assignment.CourseOfferingId,
                    SupportedFeatures.Assignment, assignment.Status == AssignmentStatus.Published,
                    assignment.Deadline!.Value)))
            .ToArray();
    }
}

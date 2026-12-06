using Application.Activities;
using Application.Assignments;
using Application.Submissions;
using Domain.Activities;
using Infrastructure.Dashboard;

namespace Infrastructure.Submissions;

// Početni pregled izvodi stanje iz sačuvane predaje, bez paralelnog upisa
// kopije u InMemoryActivityStore.
public sealed class AssignmentActivitySubmissionReader(
    IStudentAssignmentReader assignments,
    ISubmissionRepository submissions,
    IActivityReader otherActivities,
    IActivitySubmissionReader otherSubmissions) : IActivitySubmissionReader
{
    public async Task<IReadOnlyList<ActivitySubmission>> ListForStudentAsync(
        Guid studentId, Guid offeringId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var activities = await otherActivities.ListForOfferingAsync(offeringId, cancellationToken);
        var otherIds = activities.Where(activity => activity.ActivityType != SupportedFeatures.Assignment)
            .Select(activity => activity.Id).ToHashSet();
        var others = await otherSubmissions.ListForStudentAsync(studentId, offeringId, cancellationToken);
        var result = others.Where(submission => otherIds.Contains(submission.ActivityId)).ToList();

        var tasks = await assignments.ListForOfferingAsync(offeringId, cancellationToken);
        foreach (var assignment in tasks.Where(task => task.CourseOfferingId == offeringId))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var submission = await submissions.FindCurrentAsync(assignment.Id, studentId);
            if (submission is not null)
                result.Add(new ActivitySubmission(submission.Id, assignment.Id, studentId));
        }

        cancellationToken.ThrowIfCancellationRequested();
        return result;
    }
}

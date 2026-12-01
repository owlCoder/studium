using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace Domain.Activities;

/// <summary>
/// Predaja studenta za jednu aktivnost. Važeća je samo dok je u stanju <see cref="ActivitySubmissionState.Submitted"/>.
/// Model samo čuva stanje; ulaz proverava mesto koje predaju dodaje (<c>InMemoryActivityStore.AddSubmission</c>).
/// </summary>
public sealed class ActivitySubmission
{
    public Guid Id { get; }
    public Guid ActivityId { get; }
    public Guid StudentId { get; }
    public ActivitySubmissionState State { get; }

    public bool IsValid => State == ActivitySubmissionState.Submitted;

    public ActivitySubmission(Guid id, Guid activityId, Guid studentId, ActivitySubmissionState state = ActivitySubmissionState.Submitted)
    {
        Id = id;
        ActivityId = activityId;
        StudentId = studentId;
        State = state;
    }
}

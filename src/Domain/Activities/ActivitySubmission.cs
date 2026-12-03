using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


using Domain.Common;

namespace Domain.Activities;

/// <summary>
/// Predaja studenta za jednu aktivnost. Važeća je samo dok je u stanju <see cref="ActivitySubmissionState.Submitted"/>.
/// Ispravnost ulaza proverava <see cref="Validate"/>; skladište ga poziva pre upisa.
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

    public Result Validate()
    {
        if (Id == Guid.Empty)
        {
            return Result.Failure(ActivityErrorCodes.SubmissionRequired);
        }
        if (StudentId == Guid.Empty)
        {
            return Result.Failure(ActivityErrorCodes.StudentRequired);
        }

        return Result.Success();
    }
}

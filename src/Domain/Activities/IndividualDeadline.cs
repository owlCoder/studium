using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Domain.Common;

namespace Domain.Activities;

/// <summary>
/// US-7.9: pojedinačni rok jednog studenta za jednu aktivnost (produženje roka iz ST-015).
/// Kada postoji, ima prednost nad zajedničkim rokom aktivnosti, isto kao u ST-015
/// (<c>StudentZadatakRok.IzracunajPrimenljiviRok</c>).
/// Ispravnost ulaza proverava <see cref="Validate"/>; skladište ga poziva pre upisa.
/// </summary>
public sealed class IndividualDeadline
{
    public Guid ActivityId { get; }
    public Guid StudentId { get; }
    public DateTimeOffset Deadline { get; }

    public IndividualDeadline(Guid activityId, Guid studentId, DateTimeOffset deadline)
    {
        ActivityId = activityId;
        StudentId = studentId;
        Deadline = deadline;
    }

    public Result Validate()
    {
        return StudentId == Guid.Empty
            ? Result.Failure(ActivityErrorCodes.StudentRequired)
            : Result.Success();
    }
}

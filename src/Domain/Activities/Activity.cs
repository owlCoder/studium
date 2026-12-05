using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Domain.Common;

namespace Domain.Activities;

/// <summary>
/// Aktivnost (obaveza) studenta na jednom izvođenju predmeta, onako kako je vidi pravilo otvorene aktivnosti.
/// Nije kopija zadatka iz ST-011: sadrži samo polja koja pravilo zahteva.
/// ActivityType je oznaka vrste iz Mileninog registra (US-7.6), npr. "assignment".
/// Ispravnost ulaza proverava <see cref="Validate"/>; skladište ga poziva pre upisa.
/// </summary>
public sealed class Activity
{
    public Guid Id { get; }
    public Guid OfferingId { get; }
    public string ActivityType { get; }
    public bool IsPublished { get; }
    public DateTimeOffset Deadline { get; }

    public Activity(Guid id, Guid offeringId, string activityType, bool isPublished, DateTimeOffset deadline)
    {
        Id = id;
        OfferingId = offeringId;
        ActivityType = activityType?.Trim().ToLowerInvariant() ?? string.Empty;
        IsPublished = isPublished;
        Deadline = deadline;
    }

    public Result Validate()
    {
        if (Id == Guid.Empty)
        {
            return Result.Failure(ActivityErrorCodes.ActivityRequired);
        }
        if (OfferingId == Guid.Empty)
        {
            return Result.Failure(ActivityErrorCodes.OfferingRequired);
        }
        if (ActivityType.Length == 0)
        {
            return Result.Failure(ActivityErrorCodes.ActivityTypeRequired);
        }

        return Result.Success();
    }
}

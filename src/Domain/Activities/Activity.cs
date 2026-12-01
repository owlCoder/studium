using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Activities;

/// <summary>
/// Aktivnost (obaveza) studenta na jednom izvođenju predmeta, onako kako je vidi pravilo otvorene aktivnosti.
/// Nije kopija zadatka iz ST-011: sadrži samo polja koja pravilo zahteva.
/// ActivityType je oznaka vrste iz Mileninog registra (US-7.6), npr. "assignment".
/// Model samo čuva stanje; ulaz proverava mesto koje aktivnost dodaje (<c>InMemoryActivityStore.AddActivity</c>).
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
}

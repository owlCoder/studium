using Domain.Activities;

namespace Domain.TeamActivities;

/// <summary>
/// Timska (projektna) aktivnost izvođenja predmeta. Kanonski zapis je
/// <see cref="Domain.Activities.Activity"/> (ST-007): identifikator, izvođenje, vrsta,
/// objavljenost i rok. Taj tip je <c>sealed</c> i ne čuva naziv, opis ni početak, pa ga
/// ovaj tip obavija kompozicijom — bez nasleđivanja i bez izmene ST-007 koda.
/// Neispravni podaci se ne signaliziraju izuzetkom, već rezultatom
/// <see cref="TeamActivityCreation"/>.
/// </summary>
public sealed class TeamActivity
{
    /// <summary>
    /// Oznaka vrste koja se upisuje u ST-007 zapis. Nije u registru podržanih vrsta
    /// (US-7.6), pa pravilo otvorene aktivnosti ne broji timske aktivnosti u studentske
    /// obaveze dok se ST-021 i ST-007 ne povežu.
    /// </summary>
    public const string ActivityTypeCode = "project";

    private TeamActivity(
        Activity activity,
        string name,
        string description,
        DateTime startDate)
    {
        Activity = activity;
        Name = name;
        Description = description;
        StartDate = startDate;
    }

    /// <summary>ST-007 zapis aktivnosti; jedini izvor identiteta, izvođenja i roka.</summary>
    public Activity Activity { get; }

    public Guid Id => Activity.Id;

    public Guid OfferingId => Activity.OfferingId;

    public string Name { get; }

    public string Description { get; }

    public DateTime StartDate { get; }

    /// <summary>Kraj timske aktivnosti je ujedno i rok u ST-007 zapisu.</summary>
    public DateTime EndDate => Activity.Deadline.UtcDateTime;

    public static TeamActivityCreation TryCreate(
        Guid id,
        Guid offeringId,
        string? name,
        string? description,
        DateTime startDate,
        DateTime endDate)
    {
        if (id == Guid.Empty)
        {
            return TeamActivityCreation.Failure("Identifikator mora biti zadat");
        }

        if (offeringId == Guid.Empty)
        {
            return TeamActivityCreation.Failure("Identifikator konteksta mora biti zadat");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return TeamActivityCreation.Failure("Naziv aktivnosti mora biti zadat");
        }

        if (startDate >= endDate)
        {
            return TeamActivityCreation.Failure("Datum početka aktivnosti mora biti pre datuma završetka");
        }

        // Ulazi su provereni iznad, pa ST-007 konstruktor neće baciti izuzetak.
        var activity = new Activity(
            id,
            offeringId,
            ActivityTypeCode,
            isPublished: true,
            ToDeadline(endDate));

        return TeamActivityCreation.Success(new TeamActivity(
            activity,
            name.Trim(),
            description ?? string.Empty,
            startDate));
    }

    // DateTime iz JSON-a bez oznake zone tretiramo kao UTC, da rok ne zavisi od zone servera.
    private static DateTimeOffset ToDeadline(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => new DateTimeOffset(value),
        DateTimeKind.Local => new DateTimeOffset(value.ToUniversalTime()),
        _ => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc))
    };
}

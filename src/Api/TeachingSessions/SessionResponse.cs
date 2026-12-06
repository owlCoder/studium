using Domain.TeachingSessions;

namespace Api.TeachingSessions;

/// <summary>
/// Podaci termina u odgovoru API-ja (ST-031). Stanje se šalje kao tekst
/// (Planiran, Odrzan, Otkazan), a ne kao broj.
/// </summary>
public sealed record SessionResponse(
    Guid Id,
    string Kind,
    Guid OfferingId,
    Guid? GroupId,
    DateTime StartsAt,
    DateTime EndsAt,
    string Location,
    string State)
{
    public static SessionResponse From(TeachingSession session) => new(
        session.Id,
        session.Kind,
        session.OfferingId,
        session.GroupId,
        session.StartsAt,
        session.EndsAt,
        session.Location,
        session.State.ToString());
}

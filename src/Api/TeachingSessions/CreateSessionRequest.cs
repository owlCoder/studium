namespace Api.TeachingSessions;

/// <summary>
/// Podaci za unos termina (ST-031). <see cref="GroupId"/> je prazan kada je
/// termin za celo izvođenje.
/// </summary>
public sealed record CreateSessionRequest(
    string? Kind,
    Guid OfferingId,
    Guid? GroupId,
    DateTime StartsAt,
    DateTime EndsAt,
    string? Location);

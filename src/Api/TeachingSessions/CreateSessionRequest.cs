namespace Api.TeachingSessions;

/// <summary>
/// Podaci za unos termina (ST-031). <see cref="GroupId"/> je prazan kada je
/// termin za celo izvođenje. Početak i završetak su obavezni; ako izostanu iz
/// zahteva, ne zamenjuju se podrazumevanim datumom (1. 1. 0001).
/// </summary>
public sealed record CreateSessionRequest(
    string? Kind,
    Guid OfferingId,
    Guid? GroupId,
    DateTime? StartsAt,
    DateTime? EndsAt,
    string? Location);

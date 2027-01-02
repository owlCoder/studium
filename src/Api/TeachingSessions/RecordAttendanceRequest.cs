namespace Api.TeachingSessions;

/// <summary>
/// Podaci za unos prisustva jednog studenta (ST-032).
/// <see cref="State"/> je „Prisutan” ili „Odsutan”; napomena je opciona.
/// Izvršilac se namerno ne prima iz zahteva, već se uzima iz prijave.
/// </summary>
public sealed record RecordAttendanceRequest(string? State, string? Note);

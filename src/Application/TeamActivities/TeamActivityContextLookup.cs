namespace Application.TeamActivities;

/// <summary>
/// Rezultat razrešavanja oznake konteksta iz URL-a.
/// </summary>
public sealed record TeamActivityContextLookup(
    TeamActivityContextStatus Status,
    TeamActivityContext? Context,
    string? Error)
{
    public bool IsSuccess => Status == TeamActivityContextStatus.Found;

    public static TeamActivityContextLookup Found(TeamActivityContext context) =>
        new(TeamActivityContextStatus.Found, context, null);

    public static TeamActivityContextLookup NotFound(string error) =>
        new(TeamActivityContextStatus.NotFound, null, error);

    public static TeamActivityContextLookup Ambiguous(string error) =>
        new(TeamActivityContextStatus.Ambiguous, null, error);

    public static TeamActivityContextLookup Canceled() =>
        new(TeamActivityContextStatus.Canceled, null, "Zahtev je otkazan.");
}

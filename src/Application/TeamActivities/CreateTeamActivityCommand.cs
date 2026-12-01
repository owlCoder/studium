namespace Application.TeamActivities;

/// <summary>
/// Zahtev za kreiranje timske aktivnosti u izvođenju koje razrešava
/// <see cref="ITeamActivityContextReader"/>.
/// </summary>
public sealed record CreateTeamActivityCommand(
    string ContextSlug,
    string Name,
    string Description,
    DateTime StartDate,
    DateTime EndDate);

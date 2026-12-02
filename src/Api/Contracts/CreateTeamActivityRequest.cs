namespace Api.Contracts;

public sealed record CreateTeamActivityRequest(
    string Name,
    string Description,
    DateTime StartDate,
    DateTime EndDate);

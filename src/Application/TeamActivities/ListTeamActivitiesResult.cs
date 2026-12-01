namespace Application.TeamActivities;

public enum ListTeamActivitiesStatus
{
    Succeeded,
    Canceled
}

/// <summary>
/// Rezultat prikaza aktivnosti. Otkazan zahtev se vraća kao status,
/// bez bacanja izuzetka.
/// </summary>
public sealed record ListTeamActivitiesResult(
    ListTeamActivitiesStatus Status,
    IReadOnlyList<TeamActivityListItem> Activities)
{
    public bool IsSuccess => Status == ListTeamActivitiesStatus.Succeeded;

    public static ListTeamActivitiesResult Success(IReadOnlyList<TeamActivityListItem> activities) =>
        new(ListTeamActivitiesStatus.Succeeded, activities);

    public static ListTeamActivitiesResult Canceled() =>
        new(ListTeamActivitiesStatus.Canceled, Array.Empty<TeamActivityListItem>());
}

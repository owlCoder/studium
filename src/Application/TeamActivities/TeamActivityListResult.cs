using Domain.TeamActivities;

namespace Application.TeamActivities;

public enum TeamActivityListStatus
{
    Succeeded,
    Canceled
}

/// <summary>
/// Ishod čitanja timskih aktivnosti. Otkazivanje se vraća kao status, ne kao izuzetak.
/// </summary>
public sealed record TeamActivityListResult(
    TeamActivityListStatus Status,
    IReadOnlyList<TeamActivity> Activities)
{
    public bool IsSuccess => Status == TeamActivityListStatus.Succeeded;

    public static TeamActivityListResult Success(IReadOnlyList<TeamActivity> activities) =>
        new(TeamActivityListStatus.Succeeded, activities);

    public static TeamActivityListResult Canceled() =>
        new(TeamActivityListStatus.Canceled, Array.Empty<TeamActivity>());
}

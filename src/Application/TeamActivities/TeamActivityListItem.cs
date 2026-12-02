using Domain.TeamActivities;

namespace Application.TeamActivities;

public sealed record TeamActivityListItem(
    Guid Id,
    Guid OfferingId,
    string Name,
    string Description,
    DateTime StartDate,
    DateTime EndDate)
{
    public static TeamActivityListItem From(TeamActivity activity) =>
        new(activity.Id,
            activity.OfferingId,
            activity.Name,
            activity.Description,
            activity.StartDate,
            activity.EndDate);
}

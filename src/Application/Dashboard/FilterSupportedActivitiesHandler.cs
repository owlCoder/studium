using Domain.Dashboard;

namespace Application.Dashboard;

public sealed class FilterSupportedActivitiesHandler
{
    private readonly FeatureRegistry _registry;

    public FilterSupportedActivitiesHandler(FeatureRegistry registry)
    {
        _registry = registry;
    }

    public DashboardActivitySummaryDto Handle(IEnumerable<DashboardActivity> activities)
    {
        var items = new List<DashboardActivityItemDto>();
        foreach (var activity in activities)
        {  
            var link = _registry.BuildLink(activity.ActivityType, activity.OfferingId, activity.ItemId);
            if (!link.IsSuccess)
            {
                continue;
            }

            items.Add(new DashboardActivityItemDto(
                activity.ActivityType.Trim().ToLowerInvariant(),
                activity.Title,
                link.Value is string url ? url : string.Empty));
        }

        var counts = items
            .GroupBy(item => item.ActivityType, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

        return new DashboardActivitySummaryDto(items.Count, counts, items);
    }
}

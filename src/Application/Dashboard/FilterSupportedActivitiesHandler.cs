using Domain.Dashboard;
using Domain.Common;

namespace Application.Dashboard;

public sealed class FilterSupportedActivitiesHandler
{
    private readonly FeatureRegistry _registry;

    public FilterSupportedActivitiesHandler(FeatureRegistry registry)
    {
        _registry = registry;
    }

    public Result<DashboardActivitySummaryDto> Handle(IEnumerable<DashboardActivity>? activities)
    {
        if (activities is null)
        {
            return Result<DashboardActivitySummaryDto>.Failure(
                DashboardActivityErrorCodes.ActivitiesRequired,
                new DashboardActivitySummaryDto(0, new Dictionary<string, int>(), Array.Empty<DashboardActivityItemDto>()));
        }

        var items = new List<DashboardActivityItemDto>();
        foreach (var activity in activities)
        {
            if (activity is null)
            {
                continue;
            }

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

        return Result<DashboardActivitySummaryDto>.Success(new DashboardActivitySummaryDto(items.Count, counts, items));
    }
}

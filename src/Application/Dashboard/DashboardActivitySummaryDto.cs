namespace Application.Dashboard;

public sealed class DashboardActivitySummaryDto
{
    public DashboardActivitySummaryDto(int totalCount, IReadOnlyDictionary<string, int> countsByType, IReadOnlyList<DashboardActivityItemDto> items)
    {
        TotalCount = totalCount;
        CountsByType = countsByType;
        Items = items;
    }

    public int TotalCount { get; }
    public IReadOnlyDictionary<string, int> CountsByType { get; }
    public IReadOnlyList<DashboardActivityItemDto> Items { get; }
}

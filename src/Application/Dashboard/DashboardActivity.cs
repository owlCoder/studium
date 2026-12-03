namespace Application.Dashboard;

public sealed class DashboardActivity
{
    public DashboardActivity(string activityType, Guid offeringId, Guid itemId, string title)
    {
        ActivityType = activityType ?? string.Empty;
        OfferingId = offeringId;
        ItemId = itemId;
        Title = title;
    }

    public string ActivityType { get; }
    public Guid OfferingId { get; }
    public Guid ItemId { get; }
    public string Title { get; }
}

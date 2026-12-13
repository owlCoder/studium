namespace Application.Dashboard;

public sealed class DashboardActivityItemDto
{
    public DashboardActivityItemDto(string activityType, string title, string link)
    {
        ActivityType = activityType;
        Title = title;
        Link = link;
    }

    public string ActivityType { get; }
    public string Title { get; }
    public string Link { get; }
}

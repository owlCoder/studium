namespace Application.Home;


public sealed class OpenTaskLinkDto
{
    public OpenTaskLinkDto() { }

    public OpenTaskLinkDto(Guid activityId, string activityType, DateTimeOffset deadline, string href)
    {
        ActivityId = activityId;
        ActivityType = activityType;
        Deadline = deadline;
        Href = href;
    }

    public Guid ActivityId { get; init; }
    public string ActivityType { get; init; } = string.Empty;
    public DateTimeOffset Deadline { get; init; }
    public string Href { get; init; } = string.Empty;
}

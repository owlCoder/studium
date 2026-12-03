namespace Application.Home;


public sealed class AssignmentAccessDto
{
    public AssignmentAccessDto() { }

    public AssignmentAccessDto(Guid activityId, Guid offeringId, string activityType, bool isPublished, DateTimeOffset deadline)
    {
        ActivityId = activityId;
        OfferingId = offeringId;
        ActivityType = activityType;
        IsPublished = isPublished;
        Deadline = deadline;
    }

    public Guid ActivityId { get; init; }
    public Guid OfferingId { get; init; }
    public string ActivityType { get; init; } = string.Empty;
    public bool IsPublished { get; init; }
    public DateTimeOffset Deadline { get; init; }
}

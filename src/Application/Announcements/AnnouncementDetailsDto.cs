namespace Application.Announcements;

public sealed class AnnouncementDetailsDto
{
    public static readonly AnnouncementDetailsDto Empty = new(Guid.Empty, Guid.Empty, string.Empty, string.Empty, string.Empty, default);

    public AnnouncementDetailsDto(Guid id, Guid offeringId, string title, string body, string state, DateTimeOffset publishedAt)
    {
        Id = id;
        OfferingId = offeringId;
        Title = title;
        Body = body;
        State = state;
        PublishedAt = publishedAt;
    }

    public Guid Id { get; }
    public Guid OfferingId { get; }
    public string Title { get; }
    public string Body { get; }
    public string State { get; }
    public DateTimeOffset PublishedAt { get; }
}

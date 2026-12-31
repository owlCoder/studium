namespace Application.Announcements;

/// <summary>US-8.6: obaveštenje onako kako ga vidi student.</summary>
public sealed class StudentAnnouncementDto
{
    public StudentAnnouncementDto(Guid id, Guid offeringId, string title, string body, DateTimeOffset publishedAt, string authorName)
    {
        Id = id;
        OfferingId = offeringId;
        Title = title;
        Body = body;
        PublishedAt = publishedAt;
        AuthorName = authorName;
    }

    public Guid Id { get; }
    public Guid OfferingId { get; }
    public string Title { get; }
    public string Body { get; }
    public DateTimeOffset PublishedAt { get; }

    public string AuthorName { get; }
}

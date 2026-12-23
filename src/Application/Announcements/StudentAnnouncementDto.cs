namespace Application.Announcements;

/// <summary>US-8.6: obaveštenje onako kako ga vidi student.</summary>
public sealed record StudentAnnouncementDto(Guid Id, Guid OfferingId, string Title, string Body, DateTimeOffset PublishedAt);

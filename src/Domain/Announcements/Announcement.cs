using Domain.Common;

namespace Domain.Announcements;

/// <summary>
/// Obaveštenje na izvođenju predmeta (US-8.1): naslov, tekst, autor, izvođenje, stanje i vremena.
/// Pravila proverava <see cref="Validate"/>, bez izuzetaka.
/// </summary>
public sealed class Announcement
{
    public Guid Id { get; }
    public Guid OfferingId { get; }
    public Guid AuthorId { get; }
    public string Title { get; }
    public string Body { get; }
    public AnnouncementState State { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset PublishedAt { get; }
    public DateTimeOffset UpdatedAt { get; }

    public bool IsPublishedAtSet => PublishedAt != default;

    public Announcement()
    {
        Title = string.Empty;
        Body = string.Empty;
    }

    public Announcement(Guid id, Guid offeringId, Guid authorId, string title, string body, AnnouncementState state, DateTimeOffset createdAt, DateTimeOffset publishedAt, DateTimeOffset updatedAt)
    {
        Id = id;
        OfferingId = offeringId;
        AuthorId = authorId;
        Title = title;
        Body = body;
        State = state;
        CreatedAt = createdAt;
        PublishedAt = publishedAt;
        UpdatedAt = updatedAt;
    }

    public static Announcement CreateDraft(Guid id, Guid offeringId, Guid authorId, string title, string body, DateTimeOffset now) =>
        new(id, offeringId, authorId, title, body, AnnouncementState.Draft, now, default, now);

    public static Announcement Restore(Guid id, Guid offeringId, Guid authorId, string title, string body, AnnouncementState state, DateTimeOffset createdAt, DateTimeOffset publishedAt, DateTimeOffset updatedAt) =>
        new(id, offeringId, authorId, title, body, state, createdAt, publishedAt, updatedAt);

    public Result Validate()
    {
        if (Id == Guid.Empty)
        {
            return Result.Failure(AnnouncementErrorCodes.AnnouncementRequired);
        }
        if (OfferingId == Guid.Empty)
        {
            return Result.Failure(AnnouncementErrorCodes.OfferingRequired);
        }
        if (AuthorId == Guid.Empty)
        {
            return Result.Failure(AnnouncementErrorCodes.AuthorRequired);
        }
        if (string.IsNullOrWhiteSpace(Title))
        {
            return Result.Failure(AnnouncementErrorCodes.TitleRequired);
        }
        if (string.IsNullOrWhiteSpace(Body))
        {
            return Result.Failure(AnnouncementErrorCodes.BodyRequired);
        }
        if (!Enum.IsDefined(State))
        {
            return Result.Failure(AnnouncementErrorCodes.StateInvalid);
        }

        var mustHavePublishedAt = State != AnnouncementState.Draft;
        if (IsPublishedAtSet != mustHavePublishedAt)
        {
            return Result.Failure(AnnouncementErrorCodes.PublishedAtInvalid);
        }

        if (UpdatedAt < CreatedAt || (IsPublishedAtSet && PublishedAt < CreatedAt))
        {
            return Result.Failure(AnnouncementErrorCodes.TimesInvalid);
        }

        return Result.Success();
    }
}

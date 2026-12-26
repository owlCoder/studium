namespace Domain.Announcements;

// US-8.1
public static class AnnouncementErrorCodes
{
    public const string AnnouncementRequired = "AnnouncementRequired";
    public const string OfferingRequired = "OfferingRequired";
    public const string AuthorRequired = "AuthorRequired";
    public const string TitleRequired = "TitleRequired";
    public const string BodyRequired = "BodyRequired";
    public const string StateInvalid = "StateInvalid";
    public const string PublishedAtInvalid = "PublishedAtInvalid";
    public const string TimesInvalid = "TimesInvalid";
    public const string OnlyDraftCanBePublished = "OnlyDraftCanBePublished";
    public const string OnlyPublishedCanBeWithdrawn = "OnlyPublishedCanBeWithdrawn";
}

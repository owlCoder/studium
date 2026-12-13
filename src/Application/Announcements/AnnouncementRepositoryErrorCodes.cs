namespace Application.Announcements;

// US-8.1: kodovi neuspeha upisa u tabelu obaveštenja.
public static class AnnouncementRepositoryErrorCodes
{
    public const string AlreadyExists = "AnnouncementAlreadyExists";
    public const string NotFound = "AnnouncementNotFound";
    public const string StorageUnavailable = "AnnouncementStorageUnavailable";
}

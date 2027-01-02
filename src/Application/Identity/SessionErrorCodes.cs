namespace Application.Identity;

public static class SessionErrorCodes
{
    public const string TokenRequired = "TokenRequired";
    public const string UserRequired = "UserRequired";
    public const string SessionNotFound = "SessionNotFound";
    public const string AccountInactive = "AccountInactive";
    public const string StorageUnavailable = "SessionStorageUnavailable";
}

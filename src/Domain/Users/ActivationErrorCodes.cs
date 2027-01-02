namespace Domain.Users;

public static class ActivationErrorCodes
{
    public const string NotAuthenticated = "NotAuthenticated";
    public const string NotAuthorized = "NotAuthorized";
    public const string CodeRequired = "ActivationCodeRequired";
    public const string UserNotFound = "UserNotFound";
    public const string CodeNotFound = "ActivationCodeNotFound";
    public const string AlreadyActivated = "AccountAlreadyActivated";
    public const string CodeExpired = "ActivationCodeExpired";
    public const string CodeAlreadyUsed = "ActivationCodeAlreadyUsed";
}

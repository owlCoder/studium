namespace Domain.Users;

/// <summary>ST-002: razlozi odbijanja u vezi sa lozinkom i čuvanjem naloga.</summary>
public static class PasswordErrorCodes
{
    public const string PasswordRequired = "PasswordRequired";
    public const string PasswordHashRequired = "PasswordHashRequired";
    public const string UserStatusInvalid = "UserStatusInvalid";
}

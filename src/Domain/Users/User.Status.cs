namespace Domain.Users;

public enum UserStatus
{
    Active,
    Inactive,
    Suspended
}

public sealed partial class User
{
    public UserStatus Status { get; private set; } = UserStatus.Active;

    public bool IsActive => Status == UserStatus.Active;

    public void Deactivate()
    {
        if (Status == UserStatus.Inactive)
            throw new InvalidOperationException("Nalog je već deaktiviran.");

        Status = UserStatus.Inactive;
    }
}
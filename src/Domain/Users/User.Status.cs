using Domain.Common;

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

    public Result TryDeactivate()
    {
        if (Status == UserStatus.Inactive)
        {
            return Result.Failure(UserErrors.UserAlreadyInactive);
        }

        Status = UserStatus.Inactive;

        return Result.Success();
    }
}

using Domain.Results;

namespace Domain.Users;

public sealed partial class User
{
    public bool IsActivated { get; private set; }
    public DateTimeOffset? ActivatedAtUtc { get; private set; }

    public Result Activate(DateTimeOffset nowUtc)
    {
        if (IsActivated)
        {
            return Result.Failure(new Error(ActivationErrorCodes.AlreadyActivated, "Nalog je već aktiviran."));
        }
        IsActivated = true;
        ActivatedAtUtc = nowUtc;
        return Result.Success();
    }
}

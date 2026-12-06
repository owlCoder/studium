namespace Domain.Users;

public sealed partial class User
{
    public bool IsActivated { get; private set; }
    public DateTimeOffset? ActivatedAtUtc { get; private set; }

    public void Activate(DateTimeOffset nowUtc)
    {
        if (IsActivated)
        {
            throw new InvalidOperationException("Nalog je već aktiviran.");
        }
        IsActivated = true;
        ActivatedAtUtc = nowUtc;
    }
}

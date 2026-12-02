namespace Application.TeamActivities;

public enum TeamActivityAddStatus
{
    Added,
    DuplicateId,
    InvalidActivity,
    Canceled
}

/// <summary>
/// Ishod čuvanja aktivnosti. Port ne baca izuzetke; svaki neuspeh je
/// eksplicitno naveden u <see cref="TeamActivityAddStatus"/>.
/// </summary>
public sealed record TeamActivityAddResult(TeamActivityAddStatus Status)
{
    public bool IsAdded => Status == TeamActivityAddStatus.Added;

    public static TeamActivityAddResult Added() =>
        new(TeamActivityAddStatus.Added);

    public static TeamActivityAddResult DuplicateId() =>
        new(TeamActivityAddStatus.DuplicateId);

    public static TeamActivityAddResult InvalidActivity() =>
        new(TeamActivityAddStatus.InvalidActivity);

    public static TeamActivityAddResult Canceled() =>
        new(TeamActivityAddStatus.Canceled);
}

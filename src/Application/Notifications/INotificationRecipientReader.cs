namespace Application.Notifications;

/// <summary>
/// Daje primaoce obaveštenja za jedno izvođenje predmeta (ST-017, KT2 US-04).
/// Application ne zna odakle dolaze podaci o upisu; to zna adapter u Infrastructure sloju.
/// </summary>
public interface INotificationRecipientReader
{
    /// <summary>
    /// Vraća studente koji imaju aktivan upis na izvođenju predmeta.
    /// </summary>
    Task<IReadOnlyList<Guid>> ListActiveStudentsAsync(
        Guid offeringId,
        CancellationToken cancellationToken = default);
}

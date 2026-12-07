namespace Application.Notifications;

/// <summary>
/// Beleženje obaveštenja o jednom poslovnom događaju (ST-017, proces 1.0).
/// Notifieri zavise od ovog interfejsa, a ne od konkretne klase (Dependency Inversion).
/// </summary>
public interface INotificationRecorder
{
    /// <summary>
    /// Vraća broj novih obaveštenja. Neispravan zahtev i duplikati ne prave obaveštenje
    /// i ne bacaju izuzetak.
    /// </summary>
    Task<int> HandleAsync(
        RecordNotificationCommand command,
        CancellationToken cancellationToken = default);
}

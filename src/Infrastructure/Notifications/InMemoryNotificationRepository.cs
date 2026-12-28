using Application.Notifications;
using Domain.Common;
using Domain.Notifications;

namespace Infrastructure.Notifications;

/// <summary>
/// Memorijsko skladište obaveštenja (ST-017, US-2); nema trajnog čuvanja podataka.
/// Isti par primalac + ključ događaja upisuje se najviše jednom.
/// Ne baca izuzetke: neispravan ulaz i nepostojeće obaveštenje vraćaju false.
/// Rad u memoriji je trenutan, pa se CancellationToken ne proverava.
/// </summary>
public sealed class InMemoryNotificationRepository : INotificationWriter, INotificationReader, INotificationStoreStatus
{
    private readonly List<Notification> _notifications = new();
    private readonly object _sync = new();

    public Task<bool> AddAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        if (notification is null)
            return Task.FromResult(false);

        lock (_sync)
        {
            if (ContainsEvent(notification.RecipientId, notification.EventKey))
                return Task.FromResult(false);

            _notifications.Add(notification);
            return Task.FromResult(true);
        }
    }

    public Task<bool> ExistsForEventAsync(
        Guid recipientId,
        string eventKey,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            return Task.FromResult(ContainsEvent(recipientId, eventKey));
        }
    }

    public Task<IReadOnlyList<Notification>> ListForRecipientAsync(
        Guid recipientId,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            IReadOnlyList<Notification> result = _notifications
                .Where(n => n.RecipientId == recipientId)
                .ToArray();
            return Task.FromResult(result);
        }
    }

    public Task<Notification?> GetByIdAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            return Task.FromResult(_notifications.FirstOrDefault(n => n.Id == notificationId));
        }
    }

    public Task<bool> SaveAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        if (notification is null)
            return Task.FromResult(false);

        lock (_sync)
        {
            var index = _notifications.FindIndex(n => n.Id == notification.Id);
            if (index < 0)
                return Task.FromResult(false);

            _notifications[index] = notification;
            return Task.FromResult(true);
        }
    }

    /// <summary>Memorija je uvek dostupna.</summary>
    public Task<Result> CheckAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Success());

    private bool ContainsEvent(Guid recipientId, string eventKey) =>
        _notifications.Any(n =>
            n.RecipientId == recipientId &&
            string.Equals(n.EventKey, eventKey?.Trim(), StringComparison.Ordinal));
}

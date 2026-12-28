using Application.Notifications;
using Domain.Common;
using Domain.Notifications;

namespace Infrastructure.Notifications;

/// <summary>
/// Trajno skladište obaveštenja u JSON fajlu (ST-017, US-01), iza istih portova kao memorijsko.
/// Fajl se učita jednom, pri prvom pristupu; svaka potvrđena promena odmah se upisuje u fajl.
/// Ako upis ne uspe, promena se poništava i vraća se false.
/// Oštećen fajl se ne prepisuje: čitanje vraća prazno, upis se odbija, a razlog je u LastError.
/// Spolja se daju kopije, da izmena objekta (npr. MarkAsRead) ne promeni skladište pre SaveAsync.
/// </summary>
public sealed class JsonNotificationRepository : INotificationWriter, INotificationReader, INotificationStoreStatus
{
    private readonly string _path;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly List<Notification> _notifications = new();
    private bool _loaded;

    public JsonNotificationRepository(string path)
    {
        _path = path ?? string.Empty;
    }

    /// <summary>Poruka o poslednjoj grešci skladišta; prazna kada je sve u redu.</summary>
    public string LastError { get; private set; } = string.Empty;

    public async Task<bool> AddAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        if (notification is null)
            return false;

        await _gate.WaitAsync();
        try
        {
            if (!EnsureLoaded() || ContainsEvent(notification.RecipientId, notification.EventKey))
                return false;

            var stored = NotificationsJsonFile.Copy(notification);
            _notifications.Add(stored);
            if (Persist())
                return true;

            _notifications.Remove(stored);
            return false;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> SaveAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        if (notification is null)
            return false;

        await _gate.WaitAsync();
        try
        {
            if (!EnsureLoaded())
                return false;

            var index = _notifications.FindIndex(n => n.Id == notification.Id);
            if (index < 0)
                return false;

            var previous = _notifications[index];
            _notifications[index] = NotificationsJsonFile.Copy(notification);
            if (Persist())
                return true;

            _notifications[index] = previous;
            return false;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> ExistsForEventAsync(
        Guid recipientId,
        string eventKey,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync();
        try
        {
            return EnsureLoaded() && ContainsEvent(recipientId, eventKey);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<Notification>> ListForRecipientAsync(
        Guid recipientId,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync();
        try
        {
            if (!EnsureLoaded())
                return Array.Empty<Notification>();

            return _notifications
                .Where(n => n.RecipientId == recipientId)
                .Select(NotificationsJsonFile.Copy)
                .ToArray();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<Notification?> GetByIdAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync();
        try
        {
            if (!EnsureLoaded())
                return null;

            var found = _notifications.FirstOrDefault(n => n.Id == notificationId);
            return found is null ? null : NotificationsJsonFile.Copy(found);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Da li skladište radi (zahtevi 4.1 i 4.3): uspeh ako je fajl ispravan ili ga još nema,
    /// neuspeh sa porukom ako je fajl oštećen ili ne može da se pročita.
    /// </summary>
    public async Task<Result> CheckAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync();
        try
        {
            return EnsureLoaded() ? Result.Success() : Result.Failure(LastError);
        }
        finally
        {
            _gate.Release();
        }
    }

    // Učitava fajl samo prvi put. Neispravan fajl se ne pamti kao učitan,
    // pa se sledeći put čita ponovo (npr. kad ga neko popravi).
    private bool EnsureLoaded()
    {
        if (_loaded)
            return true;

        var loaded = NotificationsJsonFile.Load(_path);
        if (!loaded.IsValid)
        {
            LastError = loaded.Error;
            return false;
        }

        _notifications.Clear();
        _notifications.AddRange(loaded.Notifications);
        _loaded = true;
        LastError = string.Empty;
        return true;
    }

    private bool Persist()
    {
        var written = NotificationsJsonFile.TryWrite(_path, _notifications);
        LastError = written.Error;
        return written.IsSuccess;
    }

    private bool ContainsEvent(Guid recipientId, string eventKey) =>
        _notifications.Any(n =>
            n.RecipientId == recipientId &&
            string.Equals(n.EventKey, eventKey?.Trim(), StringComparison.Ordinal));
}

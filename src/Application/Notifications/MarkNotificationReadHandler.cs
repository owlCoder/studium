namespace Application.Notifications;

/// <summary>
/// Označava obaveštenje prijavljenog korisnika kao pročitano (ST-017, US-4).
/// Tuđe obaveštenje dobija isti odgovor kao nepostojeće, da odgovor ne otkrije da postoji.
/// Ako skladište ne uspe da sačuva izmenu (SaveAsync vrati false), odgovor je NotFound, bez izuzetka.
/// Sprint 3, US-04: pre čitanja proverava da li skladište radi, pa se
/// "skladište ne radi" (Unavailable) razlikuje od "obaveštenje nije pronađeno" (NotFound).
/// </summary>
public sealed class MarkNotificationReadHandler
{
    private readonly INotificationReader _reader;
    private readonly INotificationWriter _writer;
    private readonly INotificationStoreStatus _status;

    /// <summary>Bez provere statusa (npr. konzolni demo nad memorijom, koja uvek radi).</summary>
    public MarkNotificationReadHandler(INotificationReader reader, INotificationWriter writer)
        : this(reader, writer, NotificationStoreAlwaysAvailable.Instance)
    {
    }

    public MarkNotificationReadHandler(
        INotificationReader reader,
        INotificationWriter writer,
        INotificationStoreStatus status)
    {
        _reader = reader;
        _writer = writer;
        _status = status ?? NotificationStoreAlwaysAvailable.Instance;
    }

    public async Task<MarkNotificationReadResult> HandleAsync(
        Guid notificationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var status = await _status.CheckAsync(cancellationToken);
        if (!status.IsSuccess)
            return MarkNotificationReadResult.Unavailable;

        var notification = await _reader.GetByIdAsync(notificationId, cancellationToken);
        if (notification is null || notification.RecipientId != userId)
            return MarkNotificationReadResult.NotFound;

        if (notification.IsRead)
            return MarkNotificationReadResult.Marked;

        notification.MarkAsRead();
        var saved = await _writer.SaveAsync(notification, cancellationToken);
        return saved ? MarkNotificationReadResult.Marked : MarkNotificationReadResult.NotFound;
    }
}

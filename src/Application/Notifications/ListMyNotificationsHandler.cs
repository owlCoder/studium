using Domain.Common;

namespace Application.Notifications;

/// <summary>
/// Lista obaveštenja prijavljenog korisnika, od najnovijeg ka starijem,
/// sa brojem nepročitanih (ST-017, US-3 i KT2 US-05).
/// Korisnik se uvek uzima iz prijave, nikad iz parametra zahteva.
/// Ne baca izuzetke: nepoznat korisnik dobija praznu listu.
/// Sprint 3, US-03 (zahtev 4.3): pre čitanja proverava da li skladište radi,
/// pa se "nemam obaveštenja" razlikuje od "obaveštenja nisu dostupna".
/// </summary>
public sealed class ListMyNotificationsHandler
{
    private readonly INotificationReader _reader;
    private readonly INotificationStoreStatus _status;

    /// <summary>Bez provere statusa (npr. konzolni demo nad memorijom, koja uvek radi).</summary>
    public ListMyNotificationsHandler(INotificationReader reader)
        : this(reader, AlwaysAvailable.Instance)
    {
    }

    public ListMyNotificationsHandler(INotificationReader reader, INotificationStoreStatus status)
    {
        _reader = reader;
        _status = status ?? AlwaysAvailable.Instance;
    }

    public async Task<MyNotificationsResult> HandleAsync(
        Guid recipientId,
        CancellationToken cancellationToken = default)
    {
        if (recipientId == Guid.Empty)
            return MyNotificationsResult.Empty;

        var status = await _status.CheckAsync(cancellationToken);
        if (!status.IsSuccess)
            return MyNotificationsResult.Unavailable;

        var notifications = await _reader.ListForRecipientAsync(recipientId, cancellationToken);

        var items = notifications
            .Where(n => n.RecipientId == recipientId)
            .OrderByDescending(n => n.CreatedAt)
            .Select(NotificationListItemDto.FromNotification)
            .ToArray();

        return new MyNotificationsResult(items);
    }

    /// <summary>Kada status nije zadat: smatra se da skladište radi.</summary>
    private sealed class AlwaysAvailable : INotificationStoreStatus
    {
        public static readonly AlwaysAvailable Instance = new();

        public Task<Result> CheckAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Success());
    }
}

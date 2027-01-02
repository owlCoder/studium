namespace Application.Notifications;

/// <summary>
/// Lista obaveštenja prijavljenog korisnika, od najnovijeg ka starijem,
/// sa brojem nepročitanih (ST-017, US-3 i KT2 US-05).
/// Korisnik se uvek uzima iz prijave, nikad iz parametra zahteva.
/// Ne baca izuzetke: nepoznat korisnik dobija praznu listu.
/// </summary>
public sealed class ListMyNotificationsHandler
{
    private readonly INotificationReader _reader;

    public ListMyNotificationsHandler(INotificationReader reader)
    {
        _reader = reader;
    }

    public async Task<MyNotificationsResult> HandleAsync(
        Guid recipientId,
        CancellationToken cancellationToken = default)
    {
        if (recipientId == Guid.Empty)
            return MyNotificationsResult.Empty;

        var notifications = await _reader.ListForRecipientAsync(recipientId, cancellationToken);

        var items = notifications
            .Where(n => n.RecipientId == recipientId)
            .OrderByDescending(n => n.CreatedAt)
            .Select(NotificationListItemDto.FromNotification)
            .ToArray();

        return new MyNotificationsResult(items);
    }
}

namespace Application.Notifications;

/// <summary>
/// Lista obaveštenja prijavljenog korisnika i broj nepročitanih (ST-017, KT2 US-05).
/// Prazna lista je uspešan odgovor, a ne greška.
/// </summary>
public sealed class MyNotificationsResult
{
    public IReadOnlyList<NotificationListItemDto> Items { get; }
    public int UnreadCount { get; }

    public MyNotificationsResult(IReadOnlyList<NotificationListItemDto> items)
    {
        Items = items;
        UnreadCount = items.Count(i => !i.IsRead);
    }

    public static MyNotificationsResult Empty { get; } =
        new(Array.Empty<NotificationListItemDto>());
}

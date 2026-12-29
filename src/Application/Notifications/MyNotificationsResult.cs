namespace Application.Notifications;

/// <summary>
/// Lista obaveštenja prijavljenog korisnika i broj nepročitanih (ST-017, KT2 US-05).
/// Prazna lista je uspešan odgovor, a ne greška.
/// Sprint 3, US-03 (zahtev 4.3): kada skladište ne radi, rezultat nije prazna lista,
/// nego <see cref="IsAvailable"/> = false i poruka u <see cref="Error"/>.
/// </summary>
public sealed class MyNotificationsResult
{
    /// <summary>Poruka korisniku kada obaveštenja ne mogu da se učitaju.</summary>
    public const string UnavailableMessage = "Obaveštenja trenutno nisu dostupna. Pokušajte ponovo kasnije.";

    public IReadOnlyList<NotificationListItemDto> Items { get; }
    public int UnreadCount { get; }

    /// <summary>Da li su obaveštenja učitana; false znači da skladište ne radi.</summary>
    public bool IsAvailable { get; }

    /// <summary>Razlog kada obaveštenja nisu dostupna; prazno kada jesu.</summary>
    public string Error { get; }

    public MyNotificationsResult(IReadOnlyList<NotificationListItemDto> items)
        : this(items, true, string.Empty)
    {
    }

    private MyNotificationsResult(IReadOnlyList<NotificationListItemDto> items, bool isAvailable, string error)
    {
        Items = items ?? Array.Empty<NotificationListItemDto>();
        UnreadCount = Items.Count(i => !i.IsRead);
        IsAvailable = isAvailable;
        Error = error;
    }

    public static MyNotificationsResult Empty { get; } =
        new(Array.Empty<NotificationListItemDto>());

    /// <summary>Skladište ne radi: nema stavki i nema broja, ali ima poruke.</summary>
    public static MyNotificationsResult Unavailable { get; } =
        new(Array.Empty<NotificationListItemDto>(), false, UnavailableMessage);
}

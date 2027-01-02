using Domain.Notifications;

namespace Application.Notifications;

/// <summary>
/// Jedna stavka u listi obaveštenja prijavljenog korisnika (ST-017, US-3).
/// Sadrži samo podatke koje primalac sme da vidi.
/// Vreme nastanka je trenutak (DateTimeOffset); u tekst ga pretvara ulazni sloj
/// (Api, ConsoleUi) u vremenskoj zoni korisnika, da se ne bi prikazivalo UTC vreme.
/// Ne baca izuzetke: stavku uvek pravi handler liste iz postojećeg obaveštenja.
/// </summary>
public sealed class NotificationListItemDto
{
    public Guid Id { get; }
    public NotificationEventType EventType { get; }
    public string Summary { get; }
    public DateTimeOffset CreatedAt { get; }
    public bool IsRead { get; }

    public NotificationListItemDto(
        Guid id,
        NotificationEventType eventType,
        string summary,
        DateTimeOffset createdAt,
        bool isRead)
    {
        Id = id;
        EventType = eventType;
        Summary = summary;
        CreatedAt = createdAt;
        IsRead = isRead;
    }

    public static NotificationListItemDto FromNotification(Notification notification) =>
        new(
            notification.Id,
            notification.EventType,
            notification.Summary,
            notification.CreatedAt,
            notification.IsRead);
}

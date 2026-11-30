using Domain.Common;

namespace Domain.Notifications;

/// <summary>
/// Sistemsko obaveštenje korisniku (ST-017). Jedno obaveštenje je vezano za
/// tačno jedan poslovni događaj, označen ključem <see cref="EventKey"/>.
/// </summary>
public sealed class Notification
{
    public Guid Id { get; }
    public Guid RecipientId { get; }
    public NotificationEventType EventType { get; }
    public SourceReference Source { get; }
    public string Summary { get; }
    public string EventKey { get; }
    public DateTimeOffset CreatedAt { get; }
    public bool IsRead { get; private set; }

    private Notification(
        Guid id,
        Guid recipientId,
        NotificationEventType eventType,
        SourceReference source,
        string summary,
        string eventKey,
        DateTimeOffset createdAt)
    {
        Id = id;
        RecipientId = recipientId;
        EventType = eventType;
        Source = source;
        Summary = summary;
        EventKey = eventKey;
        CreatedAt = createdAt;
        IsRead = false;
    }

    /// <summary>
    /// Pravi novo, nepročitano obaveštenje. Neispravni podaci ne bacaju izuzetak,
    /// nego vraćaju neuspeh sa porukom.
    /// </summary>
    public static Result<Notification> Create(
        Guid id,
        Guid recipientId,
        NotificationEventType eventType,
        SourceReference? source,
        string? summary,
        string? eventKey,
        DateTimeOffset createdAt)
    {
        if (id == Guid.Empty)
            return Result<Notification>.Failure("Identifikator obaveštenja mora biti zadat.");
        if (recipientId == Guid.Empty)
            return Result<Notification>.Failure("Primalac obaveštenja mora biti zadat.");
        if (!Enum.IsDefined(eventType))
            return Result<Notification>.Failure("Nepoznata vrsta događaja.");
        if (source is null)
            return Result<Notification>.Failure("Izvor obaveštenja mora biti zadat.");
        if (!Enum.IsDefined(source.Type))
            return Result<Notification>.Failure("Nepoznata vrsta izvora.");
        if (source.Id == Guid.Empty)
            return Result<Notification>.Failure("Identifikator izvora mora biti zadat.");
        if (string.IsNullOrWhiteSpace(summary))
            return Result<Notification>.Failure("Kratak opis obaveštenja je obavezan.");
        if (string.IsNullOrWhiteSpace(eventKey))
            return Result<Notification>.Failure("Ključ poslovnog događaja je obavezan.");
        if (createdAt == default)
            return Result<Notification>.Failure("Vreme nastanka mora biti zadato.");

        return Result<Notification>.Success(new Notification(
            id,
            recipientId,
            eventType,
            source,
            summary.Trim(),
            eventKey.Trim(),
            createdAt));
    }

    /// <summary>
    /// Označava obaveštenje kao pročitano (ST-017, US-4).
    /// Ponovni poziv ne menja stanje.
    /// </summary>
    public void MarkAsRead()
    {
        if (IsRead)
            return;

        IsRead = true;
    }
}

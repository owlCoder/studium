using Domain.Notifications;

namespace Application.Notifications;

/// <summary>
/// Beleži obaveštenje svakom primaocu kada se desi poslovni događaj (ST-017, KT2 US-01).
/// Primalac koji već ima obaveštenje o istom događaju ne dobija novo.
/// Vreme nastanka daje TimeProvider, da bi u testovima moglo da se zada tačno vreme.
/// </summary>
public sealed class RecordNotificationHandler
{
    private readonly INotificationReader _reader;
    private readonly INotificationWriter _writer;
    private readonly TimeProvider _time;

    public RecordNotificationHandler(
        INotificationReader reader,
        INotificationWriter writer,
        TimeProvider time)
    {
        _reader = reader;
        _writer = writer;
        _time = time;
    }

    /// <summary>
    /// Vraća broj novih obaveštenja koja su upisana.
    /// </summary>
    public async Task<int> HandleAsync(
        RecordNotificationCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.RecipientIds is null || command.RecipientIds.Count == 0)
            throw new ArgumentException("Mora postojati bar jedan primalac.", nameof(command));

        var createdAt = _time.GetUtcNow();
        var created = 0;

        foreach (var recipientId in command.RecipientIds.Distinct())
        {
            if (await _reader.ExistsForEventAsync(recipientId, command.EventKey, cancellationToken))
                continue;

            var notification = Notification.Create(
                Guid.NewGuid(),
                recipientId,
                command.EventType,
                command.Source,
                command.Summary,
                command.EventKey,
                createdAt);

            if (await _writer.AddAsync(notification, cancellationToken))
                created++;
        }

        return created;
    }
}

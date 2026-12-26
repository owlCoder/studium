using Domain.Notifications;

namespace Application.Notifications;

/// <summary>
/// Beleži obaveštenje svakom primaocu kada se desi poslovni događaj (ST-017, KT2 US-01).
/// Primalac koji već ima obaveštenje o istom događaju ne dobija novo: to odlučuje skladište,
/// koje odbija isti par primalac + ključ događaja, pa je dovoljan jedan poziv po primaocu.
/// Vreme nastanka daje TimeProvider, da bi u testovima moglo da se zada tačno vreme.
/// Neispravni podaci ne bacaju izuzetak: za njih se ništa ne upisuje.
/// </summary>
public sealed class RecordNotificationHandler : INotificationRecorder
{
    private readonly INotificationWriter _writer;
    private readonly TimeProvider _time;

    public RecordNotificationHandler(INotificationWriter writer, TimeProvider time)
    {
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
        if (command?.RecipientIds is null || command.RecipientIds.Count == 0)
            return 0;

        var createdAt = _time.GetUtcNow();
        var created = 0;

        foreach (var recipientId in command.RecipientIds.Distinct())
        {
            var notification = Notification.Create(
                Guid.NewGuid(),
                recipientId,
                command.EventType,
                command.Source,
                command.Summary,
                command.EventKey,
                createdAt);

            if (!notification.IsSuccess)
                continue;

            if (await _writer.AddAsync(notification.Value!, cancellationToken))
                created++;
        }

        return created;
    }
}

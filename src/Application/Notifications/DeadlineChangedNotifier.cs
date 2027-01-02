using System.Globalization;
using Domain.Notifications;

namespace Application.Notifications;

/// <summary>
/// Kada se promeni rok zadatka, obaveštava svakog studenta sa aktivnim upisom
/// na tom izvođenju predmeta (ST-017, KT2 US-02).
/// Ključ događaja sadrži i novi rok: dve različite promene prave dva obaveštenja,
/// a ponovljena obrada iste promene ne pravi novo. Ne baca izuzetke: neispravan
/// događaj ili izvođenje bez studenata vraća 0.
/// </summary>
public sealed class DeadlineChangedNotifier
{
    private static readonly TimeZoneInfo LocalZone = FindLocalZone();

    private readonly INotificationRecipientReader _recipients;
    private readonly INotificationRecorder _recordNotification;

    public DeadlineChangedNotifier(
        INotificationRecipientReader recipients,
        INotificationRecorder recordNotification)
    {
        _recipients = recipients;
        _recordNotification = recordNotification;
    }

    /// <summary>
    /// Vraća broj novih obaveštenja.
    /// </summary>
    public async Task<int> HandleAsync(
        DeadlineChangedEvent? change,
        CancellationToken cancellationToken = default)
    {
        if (change is null || change.AssignmentId == Guid.Empty || change.OfferingId == Guid.Empty)
            return 0;

        var students = await _recipients.ListActiveStudentsAsync(change.OfferingId, cancellationToken);
        if (students.Count == 0)
            return 0;

        var command = new RecordNotificationCommand(
            students,
            NotificationEventType.DeadlineChanged,
            new SourceReference(SourceType.Assignment, change.AssignmentId),
            Summary(change),
            EventKey(change));

        return await _recordNotification.HandleAsync(command, cancellationToken);
    }

    /// <summary>
    /// deadline-changed:{zadatak}:{novi rok}; rok u UTC da ključ ne zavisi od vremenske zone.
    /// </summary>
    public static string EventKey(DeadlineChangedEvent change) =>
        $"deadline-changed:{change.AssignmentId}:" +
        change.NewDeadline.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

    /// <summary>
    /// Opis sa nazivom zadatka i novim rokom u formatu dd.MM.yyyy. HH:mm (vreme u Beogradu).
    /// </summary>
    public static string Summary(DeadlineChangedEvent change)
    {
        var title = string.IsNullOrWhiteSpace(change.AssignmentTitle) ? "zadatak" : change.AssignmentTitle.Trim();
        var local = TimeZoneInfo.ConvertTime(change.NewDeadline, LocalZone);
        var deadline = local.ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture);
        return $"Promenjen je rok zadatka {title}: novi rok je {deadline}";
    }

    private static TimeZoneInfo FindLocalZone()
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Belgrade", out var belgrade))
            return belgrade;
        if (TimeZoneInfo.TryFindSystemTimeZoneById("Central European Standard Time", out var central))
            return central;
        return TimeZoneInfo.Utc;
    }
}

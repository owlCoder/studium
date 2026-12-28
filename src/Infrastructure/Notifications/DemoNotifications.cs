using Domain.Notifications;
using Infrastructure.Demo;

namespace Infrastructure.Notifications;

/// <summary>
/// ST-017: početna (demo) obaveštenja za demo studenta, za ručnu proveru posle pokretanja.
/// Upisuju se samo kada fajl sa obaveštenjima još ne postoji (zahtev 4.1).
/// </summary>
public static class DemoNotifications
{
    public static readonly Guid DemoAssignmentId = Guid.Parse("dddddddd-0000-0000-0000-000000000001");
    public static readonly Guid DemoSubmissionId = Guid.Parse("dddddddd-0000-0000-0000-000000000002");
    public static readonly Guid DemoReviewId = Guid.Parse("dddddddd-0000-0000-0000-000000000003");

    /// <summary>
    /// Tri obaveštenja demo studenta: objavljen zadatak (već pročitano), promenjen rok i objavljen pregled rada.
    /// </summary>
    public static IReadOnlyList<Notification> Create()
    {
        var created = new[]
        {
            Notification.Create(
                Guid.Parse("dddddddd-1000-0000-0000-000000000001"),
                DemoData.DemoStudentId,
                NotificationEventType.ContentPublished,
                new SourceReference(SourceType.Assignment, DemoAssignmentId),
                "Objavljen je zadatak Domaći zadatak 1 na predmetu ERS.",
                $"content-published:{DemoAssignmentId}",
                new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.FromHours(1))),
            Notification.Create(
                Guid.Parse("dddddddd-1000-0000-0000-000000000002"),
                DemoData.DemoStudentId,
                NotificationEventType.DeadlineChanged,
                new SourceReference(SourceType.Assignment, DemoAssignmentId),
                "Promenjen je rok zadatka Domaći zadatak 1: 15.12.2026. 23:59.",
                $"deadline-changed:{DemoAssignmentId}:20261215T225900Z",
                new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.FromHours(1))),
            Notification.Create(
                Guid.Parse("dddddddd-1000-0000-0000-000000000003"),
                DemoData.DemoStudentId,
                NotificationEventType.ReviewPublished,
                new SourceReference(SourceType.Submission, DemoSubmissionId),
                "Objavljen je pregled tvog rada za Domaći zadatak 1.",
                $"review-published:{DemoReviewId}",
                new DateTimeOffset(2026, 12, 18, 9, 30, 0, TimeSpan.FromHours(1)))
        };

        var notifications = created
            .Where(result => result.IsSuccess)
            .Select(result => result.Value)
            .OfType<Notification>()
            .ToList();

        // Prvo obaveštenje je već pročitano, da se u listi vidi razlika pročitano/nepročitano.
        if (notifications.Count > 0)
            notifications[0].MarkAsRead();

        return notifications;
    }
}

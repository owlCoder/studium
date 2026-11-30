using Application.Assignments;
using Domain.Assignments;
using Domain.Notifications;

namespace Application.Notifications;

/// <summary>
/// Kada nastavnik objavi zadatak (ST-011), obaveštava svakog studenta
/// sa aktivnim upisom na tom izvođenju predmeta (ST-017, KT2 US-04).
/// Nacrt zadatka i nepostojeći zadatak ne prave obaveštenje; tada se vraća 0, bez izuzetka.
/// </summary>
public sealed class AssignmentPublishedNotifier
{
    private readonly IAssignmentRepository _assignments;
    private readonly INotificationRecipientReader _recipients;
    private readonly RecordNotificationHandler _recordNotification;

    public AssignmentPublishedNotifier(
        IAssignmentRepository assignments,
        INotificationRecipientReader recipients,
        RecordNotificationHandler recordNotification)
    {
        _assignments = assignments;
        _recipients = recipients;
        _recordNotification = recordNotification;
    }

    /// <summary>
    /// Vraća broj novih obaveštenja.
    /// </summary>
    public async Task<int> HandleAsync(
        Guid assignmentId,
        CancellationToken cancellationToken = default)
    {
        var assignment = await _assignments.FindAsync(assignmentId, cancellationToken);
        if (assignment is null || assignment.Status != AssignmentStatus.Published)
            return 0;

        var students = await _recipients.ListActiveStudentsAsync(
            assignment.CourseOfferingId,
            cancellationToken);
        if (students.Count == 0)
            return 0;

        var command = new RecordNotificationCommand(
            students,
            NotificationEventType.ContentPublished,
            new SourceReference(SourceType.Assignment, assignment.Id),
            $"Objavljen je novi zadatak: {assignment.Title}",
            $"assignment-published:{assignment.Id}");

        return await _recordNotification.HandleAsync(command, cancellationToken);
    }
}

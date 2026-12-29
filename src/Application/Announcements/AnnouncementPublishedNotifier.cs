using Application.Notifications;
using Domain.Announcements;
using Domain.Common;
using Domain.Notifications;

namespace Application.Announcements;


public sealed class AnnouncementPublishedNotifier
{
    private readonly IAnnouncementRepository _announcements;
    private readonly INotificationRecipientReader _recipients;
    private readonly INotificationRecorder _recorder;

    public AnnouncementPublishedNotifier(IAnnouncementRepository announcements, INotificationRecipientReader recipients, INotificationRecorder recorder)
    {
        _announcements = announcements;
        _recipients = recipients;
        _recorder = recorder;
    }

    public async Task<Result> HandleAsync(Guid announcementId, CancellationToken cancellationToken = default)
    {
        var announcement = await _announcements.FindByIdAsync(announcementId, cancellationToken);
        if (announcement.State != AnnouncementState.Published)
        {
            return Result.Failure(AnnouncementNotificationErrorCodes.NotPublished);
        }

        var students = await _recipients.ListActiveStudentsAsync(announcement.OfferingId, cancellationToken);
        var command = new RecordNotificationCommand(
            students,
            NotificationEventType.ContentPublished,
            new SourceReference(SourceType.Announcement, announcement.Id),
            "Objavljeno je novo obaveštenje: " + announcement.Title,
            "announcement-published:" + announcement.Id);

        await _recorder.HandleAsync(command, cancellationToken);
        return Result.Success();
    }
}

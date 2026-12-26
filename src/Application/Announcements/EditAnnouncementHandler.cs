using Domain.Announcements;
using Domain.Common;

namespace Application.Announcements;

public sealed class EditAnnouncementHandler
{
    private readonly IAnnouncementRepository _announcements;

    private readonly IAnnouncementAccess _access;

    private readonly TimeProvider _time;

    public EditAnnouncementHandler(IAnnouncementRepository announcements, IAnnouncementAccess access, TimeProvider time)
    {
        _announcements = announcements;
        _access = access;
        _time = time;
    }

    public async Task<Result> HandleAsync(Guid userId, Guid announcementId, string title, string body, CancellationToken cancellationToken = default)
    {
        var current = await _announcements.FindByIdAsync(announcementId, cancellationToken);
        if (current.Id == Guid.Empty)
        {
            return Result.Failure(AnnouncementRepositoryErrorCodes.NotFound);
        }

        var access = await _access.CanWriteAsync(userId, current.OfferingId, cancellationToken);
        if (!access.IsSuccess)
        {
            return access;
        }
        if (current.State == AnnouncementState.Withdrawn)
        {
            return Result.Failure(EditAnnouncementErrorCodes.Withdrawn);
        }

        var edited = Announcement.Restore(current.Id, current.OfferingId, current.AuthorId, title, body, current.State, current.CreatedAt, current.PublishedAt, _time.GetUtcNow());
        var valid = edited.Validate();
        if (!valid.IsSuccess)
        {
            return valid;
        }

        return await _announcements.UpdateAsync(edited, cancellationToken);
    }
}

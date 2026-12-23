using Domain.Announcements;
using Domain.Common;

namespace Application.Announcements;

/// <summary>
/// US-8.3: objava nacrta. Pravo objave proverava US-8.4 (<see cref="IAnnouncementAccess.CanPublishAsync"/>),
/// a dozvoljen prelaz stanja domenski servis <see cref="AnnouncementPublication"/>.
/// Ponovljena objava čuva isti zapis sa istim vremenom objave, pa ne nastaje duplikat.
/// </summary>
public sealed class PublishAnnouncementHandler
{
    private readonly IAnnouncementRepository _announcements;
    private readonly IAnnouncementAccess _access;
    private readonly TimeProvider _time;
    private readonly AnnouncementPublication _publication = new();

    public PublishAnnouncementHandler(IAnnouncementRepository announcements, IAnnouncementAccess access, TimeProvider time)
    {
        _announcements = announcements;
        _access = access;
        _time = time;
    }

    public async Task<Result> HandleAsync(Guid userId, Guid announcementId, CancellationToken cancellationToken = default)
    {
        var current = await _announcements.FindByIdAsync(announcementId, cancellationToken);
        if (current.Id == Guid.Empty)
        {
            return Result.Failure(AnnouncementRepositoryErrorCodes.NotFound);
        }

        var access = await _access.CanPublishAsync(userId, current.OfferingId, cancellationToken);
        if (!access.IsSuccess)
        {
            return access;
        }

        var published = _publication.Publish(current, _time.GetUtcNow());
        if (published.IsFailure || published.Value is not Announcement announcement)
        {
            return Result.Failure(published.Error);
        }

        return await _announcements.UpdateAsync(announcement, cancellationToken);
    }
}

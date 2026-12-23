using Domain.Announcements;
using Domain.Common;

namespace Application.Announcements;

/// <summary>
/// US-8.3: povlačenje objavljenog obaveštenja. Zapis se ne briše, menja mu se samo stanje
/// (<see cref="IAnnouncementRepository.UpdateAsync"/>), pa ga studenti više ne vide (US-8.6).
/// </summary>
public sealed class WithdrawAnnouncementHandler
{
    private readonly IAnnouncementRepository _announcements;
    private readonly IAnnouncementAccess _access;
    private readonly TimeProvider _time;
    private readonly AnnouncementPublication _publication = new();

    public WithdrawAnnouncementHandler(IAnnouncementRepository announcements, IAnnouncementAccess access, TimeProvider time)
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

        var withdrawn = _publication.Withdraw(current, _time.GetUtcNow());
        if (withdrawn.IsFailure || withdrawn.Value is not Announcement announcement)
        {
            return Result.Failure(withdrawn.Error);
        }

        return await _announcements.UpdateAsync(announcement, cancellationToken);
    }
}

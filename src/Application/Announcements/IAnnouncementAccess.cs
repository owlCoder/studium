using Domain.Common;

namespace Application.Announcements;


public interface IAnnouncementAccess
{
    Task<Result> CanWriteAsync(Guid userId, Guid offeringId, CancellationToken cancellationToken = default);

    Task<Result> CanPublishAsync(Guid userId, Guid offeringId, CancellationToken cancellationToken = default);
}

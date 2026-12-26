namespace Application.Announcements;


public interface IPublishRightReader
{
    Task<bool> HasPublishRightAsync(Guid userId, Guid offeringId, CancellationToken cancellationToken = default);
}

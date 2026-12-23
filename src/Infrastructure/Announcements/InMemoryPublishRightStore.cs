using Application.Announcements;

namespace Infrastructure.Announcements;


public sealed class InMemoryPublishRightStore : IPublishRightReader
{
    private readonly HashSet<(Guid UserId, Guid OfferingId)> _rights = new();

    public void Grant(Guid userId, Guid offeringId) => _rights.Add((userId, offeringId));

    public void Revoke(Guid userId, Guid offeringId) => _rights.Remove((userId, offeringId));

    public Task<bool> HasPublishRightAsync(Guid userId, Guid offeringId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_rights.Contains((userId, offeringId)));
}

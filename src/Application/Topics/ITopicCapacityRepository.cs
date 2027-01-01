using Domain.Common;
using Domain.Topics;

namespace Application.Topics;

/// <summary>
/// Port za čuvanje broja raspoloživih dodela po temi. Ponovno čuvanje za istu
/// temu zamenjuje prethodnu vrednost.
/// </summary>
public interface ITopicCapacityRepository
{
    Task SaveAsync(
        Guid topicId,
        TopicCapacity capacity,
        CancellationToken cancellationToken = default);

    /// <summary>Neuspeh znači da broj dodela za temu još nije određen.</summary>
    Task<Result<TopicCapacity>> GetAsync(
        Guid topicId,
        CancellationToken cancellationToken = default);
}

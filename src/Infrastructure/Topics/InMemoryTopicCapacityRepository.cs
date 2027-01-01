using System.Collections.Concurrent;
using Application.Topics;
using Domain.Common;
using Domain.Topics;

namespace Infrastructure.Topics;

/// <summary>
/// Memorijski adapter za demonstraciju; vrednosti se gube pri ponovnom pokretanju.
/// Trajni adapter treba da implementira isti port.
/// </summary>
public sealed class InMemoryTopicCapacityRepository : ITopicCapacityRepository
{
    private readonly ConcurrentDictionary<Guid, TopicCapacity> _capacities = new();

    public Task SaveAsync(
        Guid topicId,
        TopicCapacity capacity,
        CancellationToken cancellationToken = default)
    {
        _capacities[topicId] = capacity;
        return Task.CompletedTask;
    }

    public Task<Result<TopicCapacity>> GetAsync(
        Guid topicId,
        CancellationToken cancellationToken = default)
    {
        var result = _capacities.TryGetValue(topicId, out var capacity)
            ? Result<TopicCapacity>.Success(capacity)
            : Result<TopicCapacity>.Failure("Broj dodela za temu još nije određen");

        return Task.FromResult(result);
    }
}

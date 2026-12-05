using Application.Content;
using Application.ContentAudience;
using Application.Groups;
using Domain.Entities;

namespace Tests.Application;

internal sealed class InMemoryAudienceStore : IContentTargetAudienceRepository
{
    private readonly Dictionary<Guid, ContentTargetAudience> _items = new();

    public Task AddOrUpdateAsync(ContentTargetAudience audience, CancellationToken cancellationToken)
    {
        _items[audience.ContentId] = audience;
        return Task.CompletedTask;
    }

    public Task<ContentTargetAudience?> GetByContentIdAsync(Guid contentId, CancellationToken cancellationToken)
    {
        _items.TryGetValue(contentId, out var audience);
        return Task.FromResult(audience);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class FixedContentReader : IContentReader
{
    private readonly IReadOnlyList<CourseContent> _items;

    public FixedContentReader(params CourseContent[] items)
    {
        _items = items;
    }

    public Task<IReadOnlyList<CourseContent>> GetByCourseAsync(Guid courseId, CancellationToken cancellationToken = default)
        => Task.FromResult(_items);
}

internal sealed class NoLegacyGroupsReader : IStudentGroupReader
{
    public Task<List<Guid>> GetActiveGroupIdsForStudentAsync(Guid studentId, CancellationToken cancellationToken = default)
        => Task.FromResult(new List<Guid>());
}
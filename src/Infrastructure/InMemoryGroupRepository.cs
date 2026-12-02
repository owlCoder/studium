using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure;

public class InMemoryGroupRepository : Application.IGroupRepository
{
    private readonly List<Domain.Entities.Group> _groups = new();
    private readonly object _lock = new();

    public InMemoryGroupRepository(IEnumerable<Domain.Entities.Group> groups)
    {
        _groups = groups.ToList();
    }

    public Task<Domain.Entities.Group?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_lock)
        {
            var group = _groups.FirstOrDefault(g => g.Id == id);

            return Task.FromResult(group);
        }
    }

    public Task AddAsync(
        Domain.Entities.Group group,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_lock)
        {
            _groups.Add(group);
        }

        return Task.CompletedTask;
    }
    public Task<IReadOnlyList<Domain.Entities.Group>> ListByCourseAsync(
        Guid courseId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_lock)
        {
            IReadOnlyList<Domain.Entities.Group> result = _groups
                .Where(g => g.CourseId == courseId)
                .OrderBy(g => g.Name)
                .ToList();

            return Task.FromResult(result);
        }
    }

    public Task<bool> UpdateAsync(
        Domain.Entities.Group group,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_lock)
        {
            var index = _groups.FindIndex(g => g.Id == group.Id);
            if (index < 0)
            {
                return Task.FromResult(false);
            }

            _groups[index] = group;
            return Task.FromResult(true);
        }
    }

    public Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_lock)
        {
            var removed = _groups.RemoveAll(g => g.Id == id) > 0;
            return Task.FromResult(removed);
        }
    }
}

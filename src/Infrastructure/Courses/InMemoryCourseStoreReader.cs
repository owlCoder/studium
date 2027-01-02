using Application.Courses;
using Domain.Courses;

namespace Infrastructure.Courses;

public sealed class InMemoryCourseStoreReader : ICourseReader
{
    private readonly InMemoryCourseStore _store;

    public InMemoryCourseStoreReader(InMemoryCourseStore store)
    {
        _store = store;
    }

    public Task<IReadOnlyList<Course>> ListAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_store.SyncRoot)
        {
            IReadOnlyList<Course> courses = _store.CoursesById.Values.ToArray();
            return Task.FromResult(courses);
        }
    }

    public Task<Course?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_store.SyncRoot)
        {
            _store.CoursesById.TryGetValue(id, out var course);
            return Task.FromResult(course);
        }
    }
}

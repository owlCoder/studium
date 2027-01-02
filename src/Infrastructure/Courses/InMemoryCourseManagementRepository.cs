using Application.Courses;
using Domain.Courses;

namespace Infrastructure.Courses;

/// <summary>
/// Repozitorijum za čitanje i izmenu postojećih predmeta.
/// Koristi zajedničko memorijsko skladište predmeta.
/// </summary>
public sealed class InMemoryCourseManagementRepository
    : ICourseManagementRepository
{
    private readonly InMemoryCourseStore _store;

    public InMemoryCourseManagementRepository(InMemoryCourseStore store)
    {
        _store = store
            ?? throw new ArgumentNullException(nameof(store));
    }

    public Task<Course?> GetByIdAsync(
        Guid courseId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_store.SyncRoot)
        {
            if (!_store.CoursesById.TryGetValue(courseId, out var course))
            {
                return Task.FromResult<Course?>(null);
            }

            return Task.FromResult<Course?>(Copy(course));
        }
    }

    public Task UpdateAsync(
        Course course,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(course);

        cancellationToken.ThrowIfCancellationRequested();

        lock (_store.SyncRoot)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!_store.CoursesById.ContainsKey(course.Id))
            {
                throw new KeyNotFoundException(
                    "Predmet nije pronađen.");
            }

            bool duplicateCode = _store.CoursesById.Values.Any(existing =>
                existing.Id != course.Id &&
                string.Equals(
                    existing.Code,
                    course.Code,
                    StringComparison.OrdinalIgnoreCase));

            if (duplicateCode)
            {
                throw new InvalidOperationException(
                    $"Predmet sa oznakom '{course.Code}' već postoji.");
            }

            _store.CoursesById[course.Id] = Copy(course);
        }

        return Task.CompletedTask;
    }

    private static Course Copy(Course course)
    {
        return new Course(
            course.Id,
            course.Code,
            course.Name,
            course.Description)
        {
            IsActive = course.IsActive
        };
    }
}


using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Application.Courses;
using Domain.Courses;

namespace Infrastructure.Courses;

public sealed class InMemoryCourseRepository : ICourseManagementRepository
{
    private readonly InMemoryCourseStore _store;

    public InMemoryCourseRepository(InMemoryCourseStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public Task<Course?> GetByIdAsync(Guid courseId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_store.SyncRoot)
        {
            return Task.FromResult(_store.CoursesById.TryGetValue(courseId, out var course) ? Copy(course) : null);
        }
    }

    public Task UpdateAsync(Course course, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(course);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_store.SyncRoot)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!_store.CoursesById.ContainsKey(course.Id))
            {
                throw new KeyNotFoundException("Predmet nije pronađen.");
            }

            foreach (var existingCourse in _store.CoursesById.Values)
            {
                if (existingCourse.Id != course.Id && string.Equals(existingCourse.Code, course.Code, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"Predmet sa oznakom '{course.Code}' već postoji.");
                }
            }

            _store.CoursesById[course.Id] = Copy(course);
        }

        return Task.CompletedTask;
    }

    private static Course Copy(Course course) => new Course(course.Id, course.Code, course.Name, course.Description) { IsActive = course.IsActive };
}

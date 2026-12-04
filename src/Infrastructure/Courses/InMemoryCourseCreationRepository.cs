using System;
using System.Threading;
using System.Threading.Tasks;

using Application.Courses;
using Domain.Courses;

namespace Infrastructure.Courses;

public sealed class InMemoryCourseCreationRepository
    : ICourseCreationRepository
{
    private readonly InMemoryCourseStore _store;

    public InMemoryCourseCreationRepository(
        InMemoryCourseStore store)
    {
        _store = store;
    }

    public Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(code))
        {
            return Task.FromResult(false);
        }

        string normalizedCode = code.Trim();

        lock (_store.SyncRoot)
        {
            foreach (var course in _store.CoursesById.Values)
            {
                if (string.Equals(
                    course.Code,
                    normalizedCode,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return Task.FromResult(true);
                }
            }
        }

        return Task.FromResult(false);
    }

    public Task AddAsync(
        Course course,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(course);

        cancellationToken.ThrowIfCancellationRequested();

        lock (_store.SyncRoot)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (_store.CoursesById.ContainsKey(course.Id))
            {
                throw new InvalidOperationException(
                    $"Predmet sa identifikatorom '{course.Id}' već postoji.");
            }

            foreach (var existingCourse in _store.CoursesById.Values)
            {
                if (string.Equals(
                    existingCourse.Code,
                    course.Code,
                    StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        $"Predmet sa oznakom '{course.Code}' već postoji.");
                }
            }

            _store.CoursesById.Add(course.Id, course);
        }

        return Task.CompletedTask;
    }
}


using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Courses;
using Domain.Common;
using Domain.Courses;

namespace Infrastructure.Courses;

public sealed class InMemoryCourseCreationRepository : ICourseCreationRepository
{
    private readonly InMemoryCourseStore _store;

    public InMemoryCourseCreationRepository(InMemoryCourseStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(code))
            return Task.FromResult(false);

        string normalizedCode = code.Trim().ToUpperInvariant();

        lock (_store.SyncRoot)
        {
            foreach (var course in _store.CoursesById.Values)
            {
                if (string.Equals(course.Code, normalizedCode, StringComparison.OrdinalIgnoreCase))
                    return Task.FromResult(true);
            }
        }

        return Task.FromResult(false);
    }

    public Task<Result> AddAsync(Course course, CancellationToken cancellationToken = default)
    {
        if (course is null)
            return Task.FromResult(Result.Failure("Predmet nije validan.", CourseErrorCodes.InvalidCourseData));

        cancellationToken.ThrowIfCancellationRequested();

        lock (_store.SyncRoot)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (_store.CoursesById.ContainsKey(course.Id))
                return Task.FromResult(Result.Failure($"Predmet sa identifikatorom '{course.Id}' već postoji.", CourseErrorCodes.InvalidCourseData));

            foreach (var existingCourse in _store.CoursesById.Values)
            {
                if (string.Equals(existingCourse.Code, course.Code, StringComparison.OrdinalIgnoreCase))
                    return Task.FromResult(Result.Failure($"Predmet sa oznakom '{course.Code}' već postoji.", CourseErrorCodes.DuplicateCourseCode));
            }

            _store.CoursesById.Add(course.Id, course);
        }

        return Task.FromResult(Result.Success());
    }
}

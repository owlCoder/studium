
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Courses;
using Domain.Courses;
using Domain.Common;

namespace Infrastructure.Courses;

public sealed class InMemoryCourseRepository : ICourseRepository, ICourseReader
{
    private readonly InMemoryCourseStore _store;
    private readonly InMemoryCourseCreationRepository _creationRepository;

    public InMemoryCourseRepository(InMemoryCourseStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _creationRepository = new InMemoryCourseCreationRepository(store);
    }

    public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default) => _creationRepository.ExistsByCodeAsync(code, cancellationToken);
    public Task<Result> AddAsync(Course course, CancellationToken cancellationToken = default) => _creationRepository.AddAsync(course, cancellationToken);

    public Task<Course?> GetByIdAsync(Guid courseId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_store.SyncRoot)
        {
            return Task.FromResult(_store.CoursesById.TryGetValue(courseId, out var course) ? Copy(course) : null);
        }
    }

    public Task<Course?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) => GetByIdAsync(id, cancellationToken);

    public Task<Result> UpdateAsync(Course course, CancellationToken cancellationToken = default)
    {
        if (course is null)
            return Task.FromResult(Result.Failure("Predmet nije validan.", CourseErrorCodes.InvalidCourseData));

        cancellationToken.ThrowIfCancellationRequested();

        lock (_store.SyncRoot)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!_store.CoursesById.ContainsKey(course.Id))
                return Task.FromResult(Result.Failure("Predmet nije pronađen.", CourseErrorCodes.CourseNotFound));

            foreach (var existingCourse in _store.CoursesById.Values)
            {
                if (existingCourse.Id != course.Id && string.Equals(existingCourse.Code, course.Code, StringComparison.OrdinalIgnoreCase))
                    return Task.FromResult(Result.Failure($"Predmet sa oznakom '{course.Code}' već postoji.", CourseErrorCodes.DuplicateCourseCode));
            }

            _store.CoursesById[course.Id] = Copy(course);
        }

        return Task.FromResult(Result.Success());
    }

    public Task<IReadOnlyList<Course>> ListAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_store.SyncRoot)
        {
            IReadOnlyList<Course> courses = _store.CoursesById.Values.Select(Copy).ToArray();
            return Task.FromResult(courses);
        }
    }

    private static Course Copy(Course course) => new Course(course.Id, course.Code, course.Name, course.Description) { IsActive = course.IsActive };
}

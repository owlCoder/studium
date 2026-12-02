
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Courses;
using Domain.Courses;

namespace Infrastructure.Courses;

public sealed class InMemoryCourseRepository : ICourseRepository, ICourseReader
{
    private readonly List<Course> _courses;

    public InMemoryCourseRepository(IEnumerable<Course> courses)
    {
        _courses = courses.ToList();
    }

    public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_courses.Any(c => c.Code == code));
    }

    public Task AddAsync(Course course, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _courses.Add(course);
        return Task.CompletedTask;
    }

    public Task<Course?> GetByIdAsync(Guid courseId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_courses.FirstOrDefault(c => c.Id == courseId));
    }

    public Task<Course?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_courses.FirstOrDefault(c => c.Id == id));
    }

    public Task UpdateAsync(Course course, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var index = _courses.FindIndex(c => c.Id == course.Id);

        if (index < 0)
            throw new KeyNotFoundException("Predmet nije pronađen.");

        _courses[index] = course;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Course>> ListAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<Course>>(_courses.ToArray());
    }
}

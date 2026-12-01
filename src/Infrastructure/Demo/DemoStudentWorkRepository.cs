using Application.Works;
using Domain.Works;

namespace Infrastructure.Demo;

/// <summary>
/// Demonstraciona implementacija <see cref="IStudentWorkRepository"/> u memoriji.
/// </summary>
public sealed class DemoStudentWorkRepository : IStudentWorkRepository
{
    private readonly List<StudentWork> _works = new();

    public Task<IReadOnlyList<StudentWork>> GetByStudentAsync(
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<StudentWork> result = _works
            .Where(w => w.StudentId == studentId)
            .ToList();

        return Task.FromResult(result);
    }

    public Task AddAsync(
        StudentWork work,
        CancellationToken cancellationToken = default)
    {
        _works.Add(work);
        return Task.CompletedTask;
    }
}

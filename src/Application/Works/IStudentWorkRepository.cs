using Domain.Works;

namespace Application.Works;

public interface IStudentWorkRepository
{
    /// <summary>
    /// Vraća SVE radove studenta — bez obzira na status članstva.
    /// Ključno: prekinut student vidi svoju istoriju.
    /// </summary>
    Task<IReadOnlyList<StudentWork>> GetByStudentAsync(
        Guid studentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Upisuje novi rad studenta (predaja rada).
    /// </summary>
    Task AddAsync(
        StudentWork work,
        CancellationToken cancellationToken = default);
}

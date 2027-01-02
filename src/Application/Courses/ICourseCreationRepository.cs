using System.Threading;
using System.Threading.Tasks;
using Domain.Common;
using Domain.Courses;

namespace Application.Courses;

public interface ICourseCreationRepository
{
    // Postojeći potpisi zadržani su radi kompatibilnosti
    // sa ostalim delovima projekta.

    Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Course course,
        CancellationToken cancellationToken = default);

    // Nove metode koriste Result umesto bacanja exceptiona.

    Task<Result<bool>> TryExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default);

    Task<Result> TryAddAsync(
        Course? course,
        CancellationToken cancellationToken = default);
}

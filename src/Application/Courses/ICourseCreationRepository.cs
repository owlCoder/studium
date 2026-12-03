using System.Threading;
using System.Threading.Tasks;
using Domain.Common;
using Domain.Courses;

namespace Application.Courses;

public interface ICourseCreationRepository
{
    Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default);

    Task<Result> AddAsync(
        Course course,
        CancellationToken cancellationToken = default);
}

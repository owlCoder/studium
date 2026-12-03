using System.Threading;
using System.Threading.Tasks;
using Domain.Courses;

namespace Application.Courses;

public interface ICourseCreationRepository
{
    Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Course course,
        CancellationToken cancellationToken = default);
}

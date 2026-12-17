using System;
using System.Threading;
using System.Threading.Tasks;
using Domain.Courses;

namespace Application.Courses;

public interface ICourseManagementRepository
{
    Task<Course?> GetByIdAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Course course,
        CancellationToken cancellationToken = default);
}

using System;
using System.Threading;
using System.Threading.Tasks;
using Domain.Common;
using Domain.Courses;

namespace Application.Courses;

public interface ICourseManagementRepository
{
    Task<Course?> GetByIdAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<Result> UpdateAsync(
        Course course,
        CancellationToken cancellationToken = default);
}

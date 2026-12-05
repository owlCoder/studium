using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application;

public interface IGroupRepository 
{
    Task<Domain.Entities.Group?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task AddAsync(
    Domain.Entities.Group group,
    CancellationToken cancellationToken);

    Task<IReadOnlyList<Domain.Entities.Group>> ListByCourseAsync(
        Guid courseId,
        CancellationToken cancellationToken);

    Task<bool> UpdateAsync(
        Domain.Entities.Group group,
        CancellationToken cancellationToken);

    Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken);
}
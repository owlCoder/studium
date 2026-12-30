using Domain.Academic;
using Domain.Common;

namespace Application.Academic;

public interface IAcademicYearRepository
{
    Task<bool> ExistsByLabelAsync(
        string label, CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<AcademicYear>>> ListByIdAsync(
        Guid id, CancellationToken cancellationToken = default);

    Task<bool> TryAddAsync(
        AcademicYear year, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AcademicYear>> ListAsync(
        CancellationToken cancellationToken = default);

    Task<bool> TryUpdateAsync(
        AcademicYear year, CancellationToken cancellationToken = default);
}

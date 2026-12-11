using Domain.Common;
using Domain.Enrollments;

namespace Application.Enrollments;

/// <summary>
/// Guard koji sprečava predaju radova studentu bez aktivnog članstva (ST-006).
/// </summary>
public sealed class EnrollmentGuard
{
    private readonly IEnrollmentReader _reader;

    public EnrollmentGuard(IEnrollmentReader reader)
        => _reader = reader;

    /// <summary>
    /// Proverava da student ima aktivno članstvo pre predaje rada.
    /// Ako članstvo ne postoji ili je prekinuto, vraća neuspeh sa razlogom (ADR-0006).
    /// </summary>
    public async Task<Result> EnsureCanSubmitWorkAsync(
        Guid courseOfferingId,
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        var active = await _reader.GetActiveAsync(
            courseOfferingId, studentId, cancellationToken);

        if (active is null || !active.IsActive)
            return Result.Failure(EnrollmentErrors.NoActiveEnrollment);

        return Result.Success();
    }
}

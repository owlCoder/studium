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
    /// Proverava da li student ima aktivno članstvo pre predaje rada.
    /// Vraća <c>false</c> ako članstvo ne postoji ili je prekinuto.
    /// </summary>
    public async Task<bool> CanSubmitWorkAsync(
        Guid courseOfferingId,
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        var active = await _reader.GetActiveAsync(
            courseOfferingId, studentId, cancellationToken);

        return active is not null && active.IsActive;
    }
}

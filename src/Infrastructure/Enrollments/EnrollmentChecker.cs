using Application.Enrollments;
using Application.Submissions;

namespace Infrastructure.Enrollments;

/// <summary>
/// Implementacija IEnrollmentChecker (ST-012) nad EnrollmentGuard (ST-006).
/// Vraća true samo ako student ima aktivno članstvo na datom izvođenju.
/// </summary>
public sealed class EnrollmentChecker : IEnrollmentChecker
{
    private readonly EnrollmentGuard _guard;

    public EnrollmentChecker(EnrollmentGuard guard)
        => _guard = guard;

    public async Task<bool> IsActiveMemberAsync(Guid studentId, Guid offeringId)
    {
        // IEnrollmentChecker prima (studentId, offeringId),
        // a guard prima (courseOfferingId, studentId) — obrni redosled!
        var result = await _guard.EnsureCanSubmitWorkAsync(offeringId, studentId);

        return result.IsSuccess;
    }
}

using Application.Access;
using Application.Interfaces;

namespace Infrastructure.Access;

/// <summary>
/// Članstva iz stvarnih upisa (ST-018, KT2 US-11).
/// Student je član ako ima aktivan upis (ST-006), a nastavnik je angažovan ako ima
/// pristup izvođenju. Čita se pri svakoj proveri, pa prekinut upis važi odmah.
/// Ne baca izuzetke: prazan id ili nedostupni podaci znače "nije član".
/// </summary>
public sealed class EnrollmentMembershipReader : IMembershipReader
{
    private readonly IEnrollmentRepository _enrollments;
    private readonly IOfferingAccessReader _staff;

    public EnrollmentMembershipReader(IEnrollmentRepository enrollments, IOfferingAccessReader staff)
    {
        _enrollments = enrollments;
        _staff = staff;
    }

    public async Task<bool> IsActiveStudentAsync(
        Guid userId,
        Guid offeringId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || offeringId == Guid.Empty)
            return false;

        var enrollments = await _enrollments.GetEnrollmentsByOfferingAsync(offeringId);

        return enrollments?.Any(e => e.StudentId == userId && e.IsActive) == true;
    }

    public async Task<bool> IsEngagedStaffAsync(
        Guid userId,
        Guid offeringId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || offeringId == Guid.Empty)
            return false;

        return await _staff.IsTeacherOfOfferingAsync(userId, offeringId);
    }
}

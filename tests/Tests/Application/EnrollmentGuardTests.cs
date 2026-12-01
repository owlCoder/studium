using Application.Enrollments;
using Domain.Enrollments;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class EnrollmentGuardTests
{
    // ---- Pomoćne metode ----

    private static Enrollment Active(Guid offeringId, Guid studentId) =>
        new(Guid.NewGuid(), studentId, offeringId, DateTimeOffset.UtcNow);

    private static Enrollment Ended(Guid offeringId, Guid studentId)
    {
        var e = Active(offeringId, studentId);
        e.End();
        return e;
    }

    private sealed class FakeReader : IEnrollmentReader
    {
        private readonly Enrollment? _enrollment;
        public FakeReader(Enrollment? enrollment = null) => _enrollment = enrollment;

        public Task<Enrollment?> GetActiveAsync(
            Guid courseOfferingId, Guid studentId, CancellationToken ct = default)
        {
            if (_enrollment is null || !_enrollment.IsActive)
                return Task.FromResult<Enrollment?>(null);

            return Task.FromResult<Enrollment?>(_enrollment);
        }
    }

    // ---- testovi ----

    [Test]
    public async Task CanSubmitWork_ActiveEnrollment_ReturnsTrue()
    {
        var offeringId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var guard = new EnrollmentGuard(new FakeReader(Active(offeringId, studentId)));

        var canSubmit = await guard.CanSubmitWorkAsync(offeringId, studentId);

        Assert.That(canSubmit, Is.True);
    }

    [Test]
    public async Task CanSubmitWork_EndedEnrollment_ReturnsFalse()
    {
        var offeringId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var guard = new EnrollmentGuard(new FakeReader(Ended(offeringId, studentId)));

        var canSubmit = await guard.CanSubmitWorkAsync(offeringId, studentId);

        Assert.That(canSubmit, Is.False);
    }

    [Test]
    public async Task CanSubmitWork_NoEnrollment_ReturnsFalse()
    {
        var guard = new EnrollmentGuard(new FakeReader(null));

        var canSubmit = await guard.CanSubmitWorkAsync(Guid.NewGuid(), Guid.NewGuid());

        Assert.That(canSubmit, Is.False);
    }
}

using Application.Enrollments;
using Domain.Enrollments;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class EnrollmentGuardTests
{
    // ---- Pomoćne metode ----

    private static Enrollment Active(Guid offeringId, Guid studentId) =>
        Enrollment.Create(Guid.NewGuid(), studentId, offeringId, DateTimeOffset.UtcNow).Value!;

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

    /// <summary>Čitač koji vraća zapis takav kakav jeste, i kad je prekinut.</summary>
    private sealed class RawReader : IEnrollmentReader
    {
        private readonly Enrollment? _enrollment;
        public RawReader(Enrollment? enrollment) => _enrollment = enrollment;

        public Task<Enrollment?> GetActiveAsync(
            Guid courseOfferingId, Guid studentId, CancellationToken ct = default)
            => Task.FromResult(_enrollment);
    }

    // ---- testovi ----

    [Test]
    public async Task EnsureCanSubmitWork_ActiveEnrollment_Allows()
    {
        var offeringId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var guard = new EnrollmentGuard(new FakeReader(Active(offeringId, studentId)));

        var result = await guard.EnsureCanSubmitWorkAsync(offeringId, studentId);

        Assert.That(result.IsSuccess, Is.True, result.Error);
    }

    [Test]
    public async Task EnsureCanSubmitWork_EndedEnrollment_IsRejected()
    {
        var offeringId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var guard = new EnrollmentGuard(new FakeReader(Ended(offeringId, studentId)));

        var result = await guard.EnsureCanSubmitWorkAsync(offeringId, studentId);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EnrollmentErrors.NoActiveEnrollment));
    }

    [Test]
    public async Task EnsureCanSubmitWork_NoEnrollment_IsRejected()
    {
        var guard = new EnrollmentGuard(new FakeReader(null));

        var result = await guard.EnsureCanSubmitWorkAsync(Guid.NewGuid(), Guid.NewGuid());

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EnrollmentErrors.NoActiveEnrollment));
    }

    [Test]
    public async Task EnsureCanSubmitWork_ReaderReturnsEndedRecord_IsStillRejected()
    {
        // Granični slučaj: guard ne veruje čitaču na reč, sam proverava stanje zapisa.
        var offeringId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var guard = new EnrollmentGuard(new RawReader(Ended(offeringId, studentId)));

        var result = await guard.EnsureCanSubmitWorkAsync(offeringId, studentId);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EnrollmentErrors.NoActiveEnrollment));
    }
}

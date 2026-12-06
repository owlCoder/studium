using Domain.Enrollments;
using Infrastructure.CourseEnrollments;
using NUnit.Framework;

namespace Tests.Infrastructure.Enrollments;

[TestFixture]
public sealed class InMemoryCourseEnrollmentRepositoryTests
{
    private static readonly DateTimeOffset EnrolledAt = new(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);

    private Guid _offeringId;
    private InMemoryCourseEnrollmentRepository _repository = null!;

    [SetUp]
    public void SetUp()
    {
        _offeringId = Guid.NewGuid();
        _repository = new InMemoryCourseEnrollmentRepository();
    }

    private Enrollment NewEnrollment(Guid studentId) =>
        Enrollment.Create(Guid.NewGuid(), studentId, _offeringId, EnrolledAt).Value!;

    [Test]
    public async Task TryAdd_StoresEnrollmentDateAndActiveStatus()
    {
        var enrollment = NewEnrollment(Guid.NewGuid());

        var added = await _repository.TryAddActiveEnrollmentAsync(enrollment);

        var stored = await _repository.GetByIdAsync(enrollment.Id);
        Assert.Multiple(() =>
        {
            Assert.That(added, Is.True);
            Assert.That(stored, Is.Not.Null);
            Assert.That(stored!.EnrolledAt, Is.EqualTo(EnrolledAt), "Datum upisa ne sme da se izgubi.");
            Assert.That(stored.Status, Is.EqualTo(EnrollmentStatus.Active));
        });
    }

    [Test]
    public async Task TryAdd_SecondActiveForSameStudent_IsRejectedAndStateUnchanged()
    {
        var studentId = Guid.NewGuid();
        await _repository.TryAddActiveEnrollmentAsync(NewEnrollment(studentId));

        var second = await _repository.TryAddActiveEnrollmentAsync(NewEnrollment(studentId));

        Assert.That(second, Is.False);
        Assert.That(await _repository.GetByOfferingAsync(_offeringId), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task TryAdd_AfterEnd_AllowsNewEnrollmentAndKeepsEndedOne()
    {
        var studentId = Guid.NewGuid();
        var first = NewEnrollment(studentId);
        await _repository.TryAddActiveEnrollmentAsync(first);
        first.End();

        var again = await _repository.TryAddActiveEnrollmentAsync(NewEnrollment(studentId));

        var all = await _repository.GetByOfferingAsync(_offeringId);
        Assert.Multiple(() =>
        {
            Assert.That(again, Is.True);
            Assert.That(all, Has.Count.EqualTo(2));
            Assert.That(all.Count(e => e.Status == EnrollmentStatus.Ended), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task GetActiveAsync_ReturnsOnlyActiveEnrollment()
    {
        var activeStudent = Guid.NewGuid();
        var endedStudent = Guid.NewGuid();
        await _repository.TryAddActiveEnrollmentAsync(NewEnrollment(activeStudent));
        var ended = NewEnrollment(endedStudent);
        await _repository.TryAddActiveEnrollmentAsync(ended);
        ended.End();

        var active = await _repository.GetActiveAsync(_offeringId, activeStudent);
        var none = await _repository.GetActiveAsync(_offeringId, endedStudent);

        Assert.Multiple(() =>
        {
            Assert.That(active, Is.Not.Null);
            Assert.That(active!.StudentId, Is.EqualTo(activeStudent));
            Assert.That(none, Is.Null, "Prekinuto članstvo nije aktivno.");
        });
    }

    [Test]
    public async Task GetByOfferingAsync_ReturnsOnlyThatOffering()
    {
        await _repository.TryAddActiveEnrollmentAsync(NewEnrollment(Guid.NewGuid()));
        var other = Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), EnrolledAt).Value!;
        await _repository.TryAddActiveEnrollmentAsync(other);

        var result = await _repository.GetByOfferingAsync(_offeringId);

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].CourseOfferingId, Is.EqualTo(_offeringId));
    }
}

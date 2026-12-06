using Domain.Enrollments;
using NUnit.Framework;

namespace Tests.Domain;

[TestFixture]
public sealed class EnrollmentTests
{
    private static readonly DateTimeOffset EnrolledAt =
        new(2026, 11, 1, 10, 0, 0, TimeSpan.Zero);

    private static Enrollment NewActive() =>
        Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), EnrolledAt).Value!;

    // ---------- Kreiranje ----------

    [Test]
    public void Create_ValidData_CreatesActiveEnrollment()
    {
        var result = Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), EnrolledAt);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.Multiple(() =>
        {
            Assert.That(result.Value!.Status, Is.EqualTo(EnrollmentStatus.Active));
            Assert.That(result.Value.IsActive, Is.True);
        });
    }

    [Test]
    public void Create_StoresEnrollmentDataAndDate()
    {
        var id = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();

        var enrollment = Enrollment.Create(id, studentId, offeringId, EnrolledAt).Value!;

        Assert.Multiple(() =>
        {
            Assert.That(enrollment.Id, Is.EqualTo(id));
            Assert.That(enrollment.StudentId, Is.EqualTo(studentId));
            Assert.That(enrollment.CourseOfferingId, Is.EqualTo(offeringId));
            Assert.That(enrollment.EnrolledAt, Is.EqualTo(EnrolledAt));
        });
    }

    [Test]
    public void Create_MissingId_Fails()
    {
        var result = Enrollment.Create(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), EnrolledAt);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EnrollmentErrors.MissingId));
        Assert.That(result.Value, Is.Null);
    }

    [Test]
    public void Create_MissingStudent_Fails()
    {
        var result = Enrollment.Create(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), EnrolledAt);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EnrollmentErrors.MissingStudent));
    }

    [Test]
    public void Create_MissingCourseOffering_Fails()
    {
        var result = Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, EnrolledAt);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EnrollmentErrors.MissingCourseOffering));
    }

    [Test]
    public void Create_AllIdsMissing_ReportsFirstMissingField()
    {
        // Granični slučaj: redosled provera je id, student, izvođenje.
        var result = Enrollment.Create(Guid.Empty, Guid.Empty, Guid.Empty, EnrolledAt);

        Assert.That(result.Error, Is.EqualTo(EnrollmentErrors.MissingId));
    }

    // ---------- Prekid članstva ----------

    [Test]
    public void End_ActiveEnrollment_EndsIt_AndKeepsEnrollmentData()
    {
        var enrollment = NewActive();

        var result = enrollment.End();

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.Multiple(() =>
        {
            Assert.That(enrollment.Status, Is.EqualTo(EnrollmentStatus.Ended));
            Assert.That(enrollment.IsActive, Is.False);
            // Prekid ne briše zapis: datum upisa ostaje sačuvan.
            Assert.That(enrollment.EnrolledAt, Is.EqualTo(EnrolledAt));
        });
    }

    [Test]
    public void End_AlreadyEnded_Fails_AndStateIsUnchanged()
    {
        var enrollment = NewActive();
        enrollment.End();

        var result = enrollment.End();

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EnrollmentErrors.AlreadyEnded));
        Assert.That(enrollment.Status, Is.EqualTo(EnrollmentStatus.Ended));
    }
}

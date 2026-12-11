using Application.Enrollments;
using Domain.Enrollments;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class EnrollmentConfirmationTests
{
    private static Enrollment NewActive() =>
        Enrollment.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            new DateTimeOffset(2026, 11, 1, 10, 0, 0, TimeSpan.Zero)).Value!;

    [Test]
    public void From_CopiesAllEnrollmentData()
    {
        var enrollment = NewActive();

        var result = EnrollmentConfirmation.From(enrollment);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        var confirmation = result.Value!;
        Assert.Multiple(() =>
        {
            Assert.That(confirmation.EnrollmentId, Is.EqualTo(enrollment.Id));
            Assert.That(confirmation.StudentId, Is.EqualTo(enrollment.StudentId));
            Assert.That(confirmation.CourseOfferingId, Is.EqualTo(enrollment.CourseOfferingId));
            Assert.That(confirmation.EnrolledAt, Is.EqualTo(enrollment.EnrolledAt));
            Assert.That(confirmation.Status, Is.EqualTo(EnrollmentStatus.Active));
        });
    }

    [Test]
    public void From_EndedEnrollment_ShowsEndedStatus()
    {
        var enrollment = NewActive();
        enrollment.End();

        var result = EnrollmentConfirmation.From(enrollment);

        Assert.That(result.Value!.Status, Is.EqualTo(EnrollmentStatus.Ended));
    }

    [Test]
    public void From_MissingEnrollment_Fails()
    {
        var result = EnrollmentConfirmation.From(null);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EnrollmentErrors.MissingEnrollment));
        Assert.That(result.Value, Is.Null);
    }
}

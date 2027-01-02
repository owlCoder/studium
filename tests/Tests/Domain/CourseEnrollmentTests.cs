using Domain.CourseEnrollments;
using NUnit.Framework;

namespace Tests.Domain;

[TestFixture]
public sealed class CourseEnrollmentTests
{
    [Test]
    public void Create_ValidData_ReturnsActiveEnrollmentWithDate()
    {
        var executionId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var enrolledAt = new DateTime(2026, 10, 1, 9, 0, 0, DateTimeKind.Utc);

        var result = CourseEnrollment.Create(Guid.NewGuid(), executionId, studentId, enrolledAt);

        Assert.That(result.Success, Is.True);
        var enrollment = result.Value!;
        Assert.Multiple(() =>
        {
            Assert.That(enrollment.Status, Is.EqualTo(EnrollmentStatus.Active));
            Assert.That(enrollment.CourseExecutionId, Is.EqualTo(executionId));
            Assert.That(enrollment.StudentId, Is.EqualTo(studentId));
            Assert.That(enrollment.EnrolledAt, Is.EqualTo(enrolledAt));
        });
    }

    [TestCase("id")]
    [TestCase("execution")]
    [TestCase("student")]
    public void Create_MissingIdentifier_FailsWithInvalidEnrollmentData(string missing)
    {
        var result = CourseEnrollment.Create(
            missing == "id" ? Guid.Empty : Guid.NewGuid(),
            missing == "execution" ? Guid.Empty : Guid.NewGuid(),
            missing == "student" ? Guid.Empty : Guid.NewGuid(),
            DateTime.UtcNow);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Value, Is.Null);
            Assert.That(result.Error, Is.EqualTo(CourseEnrollment.InvalidEnrollmentData));
        });
    }
}

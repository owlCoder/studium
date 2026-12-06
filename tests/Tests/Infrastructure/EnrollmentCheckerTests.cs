using Application.Enrollments;
using Domain.Enrollments;
using Infrastructure.CourseEnrollments;
using Infrastructure.Enrollments;
using NUnit.Framework;

namespace Tests.Infrastructure;

[TestFixture]
public sealed class EnrollmentCheckerTests
{
    private static EnrollmentChecker CreateChecker(
        params Enrollment[] enrollments)
    {
        var repository = new InMemoryCourseEnrollmentRepository(enrollments);
        var guard = new EnrollmentGuard(repository);
        return new EnrollmentChecker(guard);
    }

    [Test]
    public async Task IsActiveMemberAsync_ReturnsTrue_WhenEnrollmentIsActive()
    {
        var studentId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();

        var enrollment = Enrollment.Create(
            Guid.NewGuid(), studentId, offeringId, DateTimeOffset.UtcNow).Value!;

        var checker = CreateChecker(enrollment);

        var isActive = await checker.IsActiveMemberAsync(studentId, offeringId);

        Assert.That(isActive, Is.True);
    }

    [Test]
    public async Task IsActiveMemberAsync_ReturnsFalse_WhenEnrollmentIsEnded()
    {
        var studentId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();

        var enrollment = Enrollment.Create(
            Guid.NewGuid(), studentId, offeringId, DateTimeOffset.UtcNow).Value!;

        var endResult = enrollment.End();
        Assert.That(endResult.IsSuccess, Is.True);

        var checker = CreateChecker(enrollment);

        var isActive = await checker.IsActiveMemberAsync(studentId, offeringId);

        Assert.That(isActive, Is.False);
    }

    [Test]
    public async Task IsActiveMemberAsync_ReturnsFalse_WhenEnrollmentDoesNotExist()
    {
        var checker = CreateChecker();

        var isActive = await checker.IsActiveMemberAsync(
            Guid.NewGuid(), Guid.NewGuid());

        Assert.That(isActive, Is.False);
    }

    [Test]
    public async Task IsActiveMemberAsync_ReturnsFalse_ForDifferentOffering()
    {
        var studentId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        var otherOfferingId = Guid.NewGuid();

        var enrollment = Enrollment.Create(
            Guid.NewGuid(), studentId, offeringId, DateTimeOffset.UtcNow).Value!;

        var checker = CreateChecker(enrollment);

        // Isti student, ali drugo izvođenje → nema aktivnog članstva
        var isActive = await checker.IsActiveMemberAsync(studentId, otherOfferingId);

        Assert.That(isActive, Is.False);
    }
}

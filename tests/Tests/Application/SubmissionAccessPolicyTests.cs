using NUnit.Framework;
using Moq;
using Application.Submissions;

namespace Application.UnitTests.Submissions;

[TestFixture]
public class SubmissionAccessPolicyTests
{
    [Test]
    public void EnsureAccessAsync_KadaJeStudentVlasnik_DozvoljavaPristup()
    {
        // Arrange
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var studentId = Guid.NewGuid();
        var courseId = Guid.NewGuid();

        // Act & Assert
        Assert.DoesNotThrowAsync(() => 
            policy.EnsureAccessAsync(studentId, isStudent: true, submissionOwnerId: studentId, Guid.NewGuid(), courseId));
    }

    [Test]
    public void EnsureAccessAsync_KadaStudentNijeVlasnik_BacaUnauthorized()
    {
        // Arrange
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var studentId = Guid.NewGuid();
        var otherStudentId = Guid.NewGuid();
        var courseId = Guid.NewGuid();

        // Act & Assert
        Assert.ThrowsAsync<UnauthorizedAccessException>(() => 
            policy.EnsureAccessAsync(studentId, isStudent: true, submissionOwnerId: otherStudentId, Guid.NewGuid(), courseId));
    }

    [Test]
    public void EnsureAccessAsync_KadaJeNastavnikAngazovan_DozvoljavaPristup()
    {
        // Arrange
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var staffId = Guid.NewGuid();
        var courseId = Guid.NewGuid();

        staffCheckerMock.Setup(x => x.IsStaffAssignedToCourseAsync(staffId, courseId)).ReturnsAsync(true);
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);

        // Act & Assert
        Assert.DoesNotThrowAsync(() => 
            policy.EnsureAccessAsync(Guid.NewGuid(), isStudent: false, Guid.NewGuid(), staffId, courseId));
    }

    [Test]
    public void EnsureAccessAsync_KadaNastavnikNijeAngazovan_BacaUnauthorized()
    {
        // Arrange
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var staffId = Guid.NewGuid();
        var courseId = Guid.NewGuid();

        staffCheckerMock.Setup(x => x.IsStaffAssignedToCourseAsync(staffId, courseId)).ReturnsAsync(false);
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);

        // Act & Assert
        Assert.ThrowsAsync<UnauthorizedAccessException>(() => 
            policy.EnsureAccessAsync(Guid.NewGuid(), isStudent: false, Guid.NewGuid(), staffId, courseId));
    }
}
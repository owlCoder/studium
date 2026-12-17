using Application.Access;
using Application.Submissions;
using Moq;
using NUnit.Framework;

namespace Application.UnitTests.Submissions;

[TestFixture]
public class SubmissionAccessPolicyTests
{
    [Test]
    public void EnsureCanOpenSubmissionAsync_StudentOwner_AllowsAccess()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var studentId = Guid.NewGuid();
        var user = new UserContext(studentId, UserRole.Student);

        Assert.DoesNotThrowAsync(() =>
            policy.EnsureCanOpenSubmissionAsync(user, studentId, Guid.NewGuid()));
    }

    [Test]
    public void EnsureCanOpenSubmissionAsync_StudentNotOwner_ThrowsUnauthorized()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var user = new UserContext(Guid.NewGuid(), UserRole.Student);

        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            policy.EnsureCanOpenSubmissionAsync(user, Guid.NewGuid(), Guid.NewGuid()));
    }

    [Test]
    public void EnsureCanOpenSubmissionAsync_AssignedTeacher_AllowsAccess()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var staffId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        staffCheckerMock
            .Setup(x => x.IsStaffAssignedToOfferingAsync(staffId, offeringId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var user = new UserContext(staffId, UserRole.Teacher);

        Assert.DoesNotThrowAsync(() =>
            policy.EnsureCanOpenSubmissionAsync(user, Guid.NewGuid(), offeringId));
    }

    [Test]
    public void EnsureCanOpenSubmissionAsync_UnassignedTeacher_ThrowsUnauthorized()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var staffId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        staffCheckerMock
            .Setup(x => x.IsStaffAssignedToOfferingAsync(staffId, offeringId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var user = new UserContext(staffId, UserRole.Teacher);

        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            policy.EnsureCanOpenSubmissionAsync(user, Guid.NewGuid(), offeringId));
    }

    [Test]
    public void EnsureCanViewOverviewAsync_StudentRole_ThrowsUnauthorized()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var student = new UserContext(Guid.NewGuid(), UserRole.Student);

        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            policy.EnsureCanViewOverviewAsync(student, Guid.NewGuid()));
    }

    [Test]
    public void EnsureCanViewOverviewAsync_AssignedAssistant_AllowsAccess()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var assistantId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        staffCheckerMock
            .Setup(x => x.IsStaffAssignedToOfferingAsync(assistantId, offeringId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var assistant = new UserContext(assistantId, UserRole.Assistant);

        Assert.DoesNotThrowAsync(() =>
            policy.EnsureCanViewOverviewAsync(assistant, offeringId));
    }

    [Test]
    public void EnsureCanViewOverviewAsync_UnassignedTeacher_ThrowsUnauthorized()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var staffId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        staffCheckerMock
            .Setup(x => x.IsStaffAssignedToOfferingAsync(staffId, offeringId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var teacher = new UserContext(staffId, UserRole.Teacher);

        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            policy.EnsureCanViewOverviewAsync(teacher, offeringId));
    }
}
using Application.Access;
using Application.Submissions;
using Moq;
using NUnit.Framework;

namespace Application.UnitTests.Submissions;

[TestFixture]
public class SubmissionAccessPolicyTests
{
    [Test]
    public async Task CheckCanOpenSubmissionAsync_StudentOwner_ReturnsSuccess()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var studentId = Guid.NewGuid();
        var user = new UserContext(studentId, UserRole.Student);

        var result = await policy.CheckCanOpenSubmissionAsync(user, studentId, Guid.NewGuid());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Error, Is.Null);
    }

    [Test]
    public async Task CheckCanOpenSubmissionAsync_StudentNotOwner_ReturnsAccessDeniedFailure()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var user = new UserContext(Guid.NewGuid(), UserRole.Student);

        var result = await policy.CheckCanOpenSubmissionAsync(user, Guid.NewGuid(), Guid.NewGuid());

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(SubmissionAccessPolicy.AccessDeniedError));
    }

    [Test]
    public async Task CheckCanOpenSubmissionAsync_AssignedTeacher_ReturnsSuccess()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var staffId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        staffCheckerMock
            .Setup(x => x.IsStaffAssignedToOfferingAsync(staffId, offeringId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var user = new UserContext(staffId, UserRole.Teacher);

        var result = await policy.CheckCanOpenSubmissionAsync(user, Guid.NewGuid(), offeringId);

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public async Task CheckCanOpenSubmissionAsync_UnassignedTeacher_ReturnsAccessDeniedFailure()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var staffId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        staffCheckerMock
            .Setup(x => x.IsStaffAssignedToOfferingAsync(staffId, offeringId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var user = new UserContext(staffId, UserRole.Teacher);

        var result = await policy.CheckCanOpenSubmissionAsync(user, Guid.NewGuid(), offeringId);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(SubmissionAccessPolicy.AccessDeniedError));
    }

    [Test]
    public async Task CheckCanViewOverviewAsync_StudentRole_ReturnsStaffOnlyFailure()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var student = new UserContext(Guid.NewGuid(), UserRole.Student);

        var result = await policy.CheckCanViewOverviewAsync(student, Guid.NewGuid());

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(SubmissionAccessPolicy.StaffOnlyError));
    }

    [Test]
    public async Task CheckCanViewOverviewAsync_AssignedAssistant_ReturnsSuccess()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var assistantId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        staffCheckerMock
            .Setup(x => x.IsStaffAssignedToOfferingAsync(assistantId, offeringId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var assistant = new UserContext(assistantId, UserRole.Assistant);

        var result = await policy.CheckCanViewOverviewAsync(assistant, offeringId);

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public async Task CheckCanViewOverviewAsync_UnassignedTeacher_ReturnsNotAssignedFailure()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var staffId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        staffCheckerMock
            .Setup(x => x.IsStaffAssignedToOfferingAsync(staffId, offeringId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var teacher = new UserContext(staffId, UserRole.Teacher);

        var result = await policy.CheckCanViewOverviewAsync(teacher, offeringId);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(SubmissionAccessPolicy.NotAssignedToOfferingError));
    }
}
using Application.Access;
using Application.Identity;
using Application.Submissions;
using Domain.Courses;
using Domain.Offerings;
using Domain.Staff;
using Infrastructure.Engagements;
using Infrastructure.Identity;
using Infrastructure.Submissions;
using Moq;
using NUnit.Framework;

namespace Application.UnitTests.Submissions;

[TestFixture]
public class SubmissionAccessPolicyTests
{
    [Test]
<<<<<<< HEAD
    public void EnsureCanOpenSubmission_StudentOwner_AllowsAccess()
=======
    public void EnsureAccessAsync_KadaJeStudentVlasnik_DozvoljavaPristup()
>>>>>>> origin/feature/st-013-pregled-radova-tim-8
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var studentId = Guid.NewGuid();
<<<<<<< HEAD
        var user = new UserContext(studentId, UserRole.Student);

        Assert.DoesNotThrow(() =>
            policy.EnsureCanOpenSubmission(user, studentId, Guid.NewGuid()));
    }

    [Test]
    public void EnsureCanOpenSubmission_StudentNotOwner_ThrowsUnauthorized()
=======
        var offeringId = Guid.NewGuid();

        // Act & Assert
        Assert.DoesNotThrowAsync(() =>
            policy.EnsureAccessAsync(studentId, isStudent: true, submissionOwnerId: studentId, offeringId));
    }

    [Test]
    public void EnsureAccessAsync_KadaStudentNijeVlasnik_BacaUnauthorized()
>>>>>>> origin/feature/st-013-pregled-radova-tim-8
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var user = new UserContext(Guid.NewGuid(), UserRole.Student);

        Assert.Throws<UnauthorizedAccessException>(() =>
            policy.EnsureCanOpenSubmission(user, Guid.NewGuid(), Guid.NewGuid()));
    }

    [Test]
    public void EnsureCanOpenSubmission_AssignedTeacher_AllowsAccess()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var staffId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        staffCheckerMock.Setup(x => x.IsStaffAssignedToCourse(staffId, offeringId)).Returns(true);

        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var user = new UserContext(staffId, UserRole.Teacher);

        Assert.DoesNotThrow(() =>
            policy.EnsureCanOpenSubmission(user, Guid.NewGuid(), offeringId));
    }

    [Test]
    public void EnsureCanOpenSubmission_UnassignedTeacher_ThrowsUnauthorized()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var staffId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        staffCheckerMock.Setup(x => x.IsStaffAssignedToCourse(staffId, offeringId)).Returns(false);

        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var user = new UserContext(staffId, UserRole.Teacher);

        Assert.Throws<UnauthorizedAccessException>(() =>
            policy.EnsureCanOpenSubmission(user, Guid.NewGuid(), offeringId));
    }

    [Test]
    public void EnsureCanViewOverview_StudentRole_ThrowsUnauthorized()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var student = new UserContext(Guid.NewGuid(), UserRole.Student);

        Assert.Throws<UnauthorizedAccessException>(() =>
            policy.EnsureCanViewOverview(student, Guid.NewGuid()));
    }

    [Test]
    public void EnsureCanViewOverview_AssignedAssistant_AllowsAccess()
    {
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var assistantId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        staffCheckerMock.Setup(x => x.IsStaffAssignedToCourse(assistantId, offeringId)).Returns(true);

        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var assistant = new UserContext(assistantId, UserRole.Assistant);

        Assert.DoesNotThrow(() =>
            policy.EnsureCanViewOverview(assistant, offeringId));
    }

    [Test]
    public void TeachingAssignmentStaffAccessChecker_ActiveAssignment_ReturnsTrue()
    {
        var courseId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        var staffId = Guid.NewGuid();

        var course = new Course(courseId, "ERS", "Inženjerstvo");
        var offering = new Offering(offeringId, courseId, "2026/2027");
        var assignment = new TeachingAssignment(Guid.NewGuid(), offeringId, staffId, Responsibility.Teacher);

        var offeringsReader = new InMemoryStaffOfferingsReader(new[] { course }, new[] { offering }, new[] { assignment });
        var checker = new TeachingAssignmentStaffAccessChecker(offeringsReader);

        Assert.That(checker.IsStaffAssignedToCourse(staffId, offeringId), Is.True);
        Assert.That(checker.IsStaffAssignedToCourse(Guid.NewGuid(), offeringId), Is.False);
    }

    [Test]
    public async Task OpenSubmissionContentHandler_ValidSessionAndAssignedTeacher_ReturnsSubmission()
    {
        var staffId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
<<<<<<< HEAD

        var sessionReader = new InMemorySessionReader();
        var accountReader = new InMemoryAccountStatusReader();
        accountReader.SetActive(staffId, true);
        var token = sessionReader.CreateSession(staffId);

        var store = new InMemorySubmissionReviewStore();
        store.AddTask(new ReviewTask(taskId, offeringId, "Zadatak 1"));
        store.AddStaff(staffId, offeringId);
        store.AddSubmission(new SubmittedWork(submissionId, taskId, studentId, "https://example.test/rad", DateTimeOffset.UtcNow));

        var handler = new OpenSubmissionContentHandler(
            new ResolveSessionUserHandler(sessionReader, accountReader),
            store,
            store,
            new SubmissionAccessPolicy(store));

        var result = await handler.HandleAsync(token, UserRole.Teacher, submissionId);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.SubmissionId, Is.EqualTo(submissionId));
    }

    [Test]
    public void OpenSubmissionContentHandler_InvalidSession_ThrowsUnauthorized()
    {
        var sessionReader = new InMemorySessionReader();
        var accountReader = new InMemoryAccountStatusReader();
        var store = new InMemorySubmissionReviewStore();

        var handler = new OpenSubmissionContentHandler(
            new ResolveSessionUserHandler(sessionReader, accountReader),
            store,
            store,
            new SubmissionAccessPolicy(store));

        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.HandleAsync("nepostojeci-token", UserRole.Teacher, Guid.NewGuid()));
=======
        var otherStudentId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();

        // Act & Assert
        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            policy.EnsureAccessAsync(studentId, isStudent: true, submissionOwnerId: otherStudentId, offeringId));
    }

    [Test]
    public void EnsureAccessAsync_KadaJePrijavljeniNastavnikAngazovan_DozvoljavaPristup()
    {
        // Arrange
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var teacherId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();

        staffCheckerMock.Setup(x => x.IsStaffAssignedToOfferingAsync(teacherId, offeringId)).ReturnsAsync(true);
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);

        // Act & Assert
        Assert.DoesNotThrowAsync(() =>
            policy.EnsureAccessAsync(teacherId, isStudent: false, Guid.NewGuid(), offeringId));
    }

    [Test]
    public void EnsureAccessAsync_KadaNastavnikNijeAngazovan_BacaUnauthorized()
    {
        // Arrange
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var teacherId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();

        staffCheckerMock.Setup(x => x.IsStaffAssignedToOfferingAsync(teacherId, offeringId)).ReturnsAsync(false);
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);

        // Act & Assert
        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            policy.EnsureAccessAsync(teacherId, isStudent: false, Guid.NewGuid(), offeringId));
>>>>>>> origin/feature/st-013-pregled-radova-tim-8
    }

    [Test]
    public void EnsureAccessAsync_NeangazovanKorisnik_OdbijenIakoJeDrugiNastavnikAngazovan()
    {
        // Arrange: angažovan je samo assignedTeacherId; zahtev šalje neko drugi.
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var assignedTeacherId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();

        staffCheckerMock.Setup(x => x.IsStaffAssignedToOfferingAsync(assignedTeacherId, offeringId)).ReturnsAsync(true);
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);

        // Act & Assert: pravo se proverava za prijavljenog korisnika, ne za tuđi ID.
        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            policy.EnsureAccessAsync(currentUserId, isStudent: false, Guid.NewGuid(), offeringId));
        staffCheckerMock.Verify(x => x.IsStaffAssignedToOfferingAsync(currentUserId, offeringId), Times.Once);
    }

    [Test]
    public void EnsureAccessAsync_NastavnikAngazovanNaDrugomIzvodjenjuIstogPredmeta_BacaUnauthorized()
    {
        // Arrange: isti predmet, dve akademske godine = dva izvođenja.
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var teacherId = Guid.NewGuid();
        var lastYearOfferingId = Guid.NewGuid();
        var thisYearOfferingId = Guid.NewGuid();

        staffCheckerMock.Setup(x => x.IsStaffAssignedToOfferingAsync(teacherId, lastYearOfferingId)).ReturnsAsync(true);
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);

        // Act & Assert
        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            policy.EnsureAccessAsync(teacherId, isStudent: false, Guid.NewGuid(), thisYearOfferingId));
    }
}

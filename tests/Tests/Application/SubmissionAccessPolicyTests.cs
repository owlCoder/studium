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
        var offeringId = Guid.NewGuid();

        // Act & Assert
        Assert.DoesNotThrowAsync(() =>
            policy.EnsureAccessAsync(studentId, isStudent: true, submissionOwnerId: studentId, offeringId));
    }

    [Test]
    public void EnsureAccessAsync_KadaStudentNijeVlasnik_BacaUnauthorized()
    {
        // Arrange
        var staffCheckerMock = new Mock<IStaffAccessChecker>();
        var policy = new SubmissionAccessPolicy(staffCheckerMock.Object);
        var studentId = Guid.NewGuid();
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

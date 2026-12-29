using Application.Engagements;
using Domain.Courses;
using Domain.Offerings;
using Domain.Staff;
using Infrastructure.Engagements;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>ST-010, US-07: nastavno osoblje izvođenja iz evidencije angažovanja (ST-005, US-7.2).</summary>
[TestFixture]
public sealed class EngagementOfferingStaffCheckerTests
{
    private static readonly Guid CourseId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid PreviousYearOfferingId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();

    // Izvođenja su iz istog predmeta, da se vidi da se pravo ne prenosi na drugu akademsku godinu.
    private static EngagementOfferingStaffChecker CheckerWith(params TeachingAssignment[] assignments) =>
        new(new InMemoryStaffOfferingsReader(
            [new Course(CourseId, "ERS", "Elementi razvoja softvera")],
            [
                new Offering(OfferingId, CourseId, "2026/27"),
                new Offering(PreviousYearOfferingId, CourseId, "2025/26")
            ],
            assignments));

    [TestCase(Responsibility.ResponsibleTeacher)]
    [TestCase(Responsibility.Teacher)]
    [TestCase(Responsibility.Assistant)]
    public async Task IsStaffOnOfferingAsync_ActiveEngagement_ReturnsTrue(Responsibility responsibility)
    {
        var checker = CheckerWith(new TeachingAssignment(Guid.NewGuid(), OfferingId, UserId, responsibility));

        Assert.That(await checker.IsStaffOnOfferingAsync(UserId, OfferingId), Is.True);
    }

    [Test]
    public async Task IsStaffOnOfferingAsync_StaffOfAnotherOfferingOfSameCourse_ReturnsFalse()
    {
        var checker = CheckerWith(
            new TeachingAssignment(Guid.NewGuid(), PreviousYearOfferingId, UserId, Responsibility.ResponsibleTeacher));

        Assert.That(await checker.IsStaffOnOfferingAsync(UserId, OfferingId), Is.False);
    }

    [Test]
    public async Task IsStaffOnOfferingAsync_RemovedEngagement_ReturnsFalse()
    {
        var checker = CheckerWith(new TeachingAssignment(
            Guid.NewGuid(), OfferingId, UserId, Responsibility.Assistant, Guid.NewGuid(), DateTimeOffset.UtcNow));

        Assert.That(await checker.IsStaffOnOfferingAsync(UserId, OfferingId), Is.False);
    }

    // Student i svaki drugi korisnik bez angažovanja, iako izvođenje ima svog nastavnika.
    [Test]
    public async Task IsStaffOnOfferingAsync_UserWithoutEngagement_ReturnsFalse()
    {
        var checker = CheckerWith(
            new TeachingAssignment(Guid.NewGuid(), OfferingId, UserId, Responsibility.ResponsibleTeacher));

        Assert.That(await checker.IsStaffOnOfferingAsync(Guid.NewGuid(), OfferingId), Is.False);
    }

    [Test]
    public async Task IsStaffOnOfferingAsync_UnknownRole_ReturnsFalse()
    {
        var engagements = new Mock<IStaffOfferingsReader>();
        engagements.Setup(r => r.ListActiveForUserAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new TeachingOfferingDto(OfferingId, "ERS", "2026/27", Responsibility.Unknown)]);
        var checker = new EngagementOfferingStaffChecker(engagements.Object);

        Assert.That(await checker.IsStaffOnOfferingAsync(UserId, OfferingId), Is.False);
    }

    [TestCase(true, false)]
    [TestCase(false, true)]
    public async Task IsStaffOnOfferingAsync_MissingUserOrOffering_ReturnsFalseWithoutReading(
        bool missingUser, bool missingOffering)
    {
        var engagements = new Mock<IStaffOfferingsReader>();
        var checker = new EngagementOfferingStaffChecker(engagements.Object);

        var isStaff = await checker.IsStaffOnOfferingAsync(
            missingUser ? Guid.Empty : UserId,
            missingOffering ? Guid.Empty : OfferingId);

        Assert.That(isStaff, Is.False);
        engagements.VerifyNoOtherCalls();
    }

    [Test]
    public async Task IsStaffOnOfferingAsync_CanceledRequest_ReturnsFalseWithoutReading()
    {
        var engagements = new Mock<IStaffOfferingsReader>();
        var checker = new EngagementOfferingStaffChecker(engagements.Object);

        var isStaff = await checker.IsStaffOnOfferingAsync(UserId, OfferingId, new CancellationToken(canceled: true));

        Assert.That(isStaff, Is.False);
        engagements.VerifyNoOtherCalls();
    }
}

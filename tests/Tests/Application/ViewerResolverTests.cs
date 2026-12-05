using Application.Contributions;
using Application.Engagements;
using Domain.Staff;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public class ViewerResolverTests
{
    private static readonly Guid UserId = ContributionIds.Of(10);
    private static readonly Guid ErsOfferingId = ContributionIds.Of(500);
    private static readonly Guid OibOfferingId = ContributionIds.Of(501);

    private Mock<IStaffOfferingsReader> _staff = null!;
    private ViewerResolver _resolver = null!;

    [SetUp]
    public void SetUp()
    {
        _staff = new Mock<IStaffOfferingsReader>();
        _resolver = new ViewerResolver(_staff.Object);
    }

    private void Engagements(params TeachingOfferingDto[] engagements)
    {
        IReadOnlyList<TeachingOfferingDto> list = engagements;
        _staff.Setup(s => s.ListActiveForUserAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(list);
    }

    private static TeachingOfferingDto Engagement(Guid offeringId, Responsibility role) =>
        new(offeringId, "Predmet", "2026/27", role);

    [Test]
    public async Task ResolveAsync_UserWithoutEngagements_IsStudentWithOwnId()
    {
        Engagements();

        var viewer = await _resolver.ResolveAsync(UserId);

        Assert.Multiple(() =>
        {
            Assert.That(viewer.UserId, Is.EqualTo(UserId));
            Assert.That(viewer.IsTeachingStaff, Is.False);
            Assert.That(viewer.TeachingOfferingIds, Is.Empty);
        });
    }

    [TestCase(Responsibility.ResponsibleTeacher)]
    [TestCase(Responsibility.Teacher)]
    [TestCase(Responsibility.Assistant)]
    public async Task ResolveAsync_ActiveEngagement_TeachesThatOffering(Responsibility role)
    {
        Engagements(Engagement(ErsOfferingId, role));

        var viewer = await _resolver.ResolveAsync(UserId);

        Assert.Multiple(() =>
        {
            Assert.That(viewer.IsTeachingStaff, Is.True);
            Assert.That(viewer.Teaches(ErsOfferingId), Is.True);
            Assert.That(viewer.Teaches(OibOfferingId), Is.False);
        });
    }

    [Test]
    public async Task ResolveAsync_UnknownResponsibility_IsIgnored()
    {
        Engagements(Engagement(ErsOfferingId, Responsibility.Unknown));

        var viewer = await _resolver.ResolveAsync(UserId);

        Assert.That(viewer.IsTeachingStaff, Is.False);
    }

    [Test]
    public async Task ResolveAsync_MoreEngagements_CollectsEveryOfferingOnce()
    {
        Engagements(
            Engagement(ErsOfferingId, Responsibility.ResponsibleTeacher),
            Engagement(ErsOfferingId, Responsibility.Assistant),
            Engagement(OibOfferingId, Responsibility.Teacher));

        var viewer = await _resolver.ResolveAsync(UserId);

        Assert.That(viewer.TeachingOfferingIds, Is.EquivalentTo(new[] { ErsOfferingId, OibOfferingId }));
    }

    [Test]
    public async Task ResolveAsync_AsksEngagementsOfThatUserOnly()
    {
        Engagements(Engagement(ErsOfferingId, Responsibility.Teacher));

        await _resolver.ResolveAsync(UserId);

        _staff.Verify(s => s.ListActiveForUserAsync(UserId, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Test]
    public async Task ResolveAsync_EmptyUserId_IsStudentAndDoesNotAskEngagements()
    {
        var viewer = await _resolver.ResolveAsync(Guid.Empty);

        Assert.Multiple(() =>
        {
            Assert.That(viewer.UserId, Is.EqualTo(Guid.Empty));
            Assert.That(viewer.IsTeachingStaff, Is.False);
        });
        _staff.Verify(s => s.ListActiveForUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never());
    }
}

using Application.Access;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// US-10: nastavnik i asistent vide objavljeno i nacrte svojih izvođenja;
/// administrator nema pristup samo zbog uloge.
/// </summary>
[TestFixture]
public sealed class ContentAccessPolicyStaffTests
{
    private static readonly Guid Offering = Guid.NewGuid();

    private static ContentAccessPolicy Create(UserContext user, bool engaged)
    {
        var memberships = new Mock<IMembershipReader>();
        memberships
            .Setup(m => m.IsEngagedStaffAsync(user.UserId, Offering, It.IsAny<CancellationToken>()))
            .ReturnsAsync(engaged);
        return new ContentAccessPolicy(memberships.Object);
    }

    [TestCase(UserRole.Teacher, ContentState.Published, true, true)]
    [TestCase(UserRole.Teacher, ContentState.Draft, true, true)]
    [TestCase(UserRole.Teacher, ContentState.Withdrawn, true, false)]
    [TestCase(UserRole.Teacher, ContentState.Published, false, false)]
    [TestCase(UserRole.Teacher, ContentState.Draft, false, false)]
    [TestCase(UserRole.Assistant, ContentState.Published, true, true)]
    [TestCase(UserRole.Assistant, ContentState.Draft, true, true)]
    [TestCase(UserRole.Assistant, ContentState.Withdrawn, true, false)]
    [TestCase(UserRole.Assistant, ContentState.Draft, false, false)]
    [TestCase(UserRole.Administrator, ContentState.Published, false, false)]
    [TestCase(UserRole.Administrator, ContentState.Draft, false, false)]
    [TestCase(UserRole.Administrator, ContentState.Draft, true, true)]
    public async Task Staff_RoleStateAndEngagement(UserRole role, ContentState state, bool engaged, bool expected)
    {
        var user = new UserContext(Guid.NewGuid(), role);
        var policy = Create(user, engaged);

        var canView = await policy.CanViewAsync(user, Offering, state);

        Assert.That(canView, Is.EqualTo(expected));
    }

    [Test]
    public async Task Teacher_EnrolledAsStudentButNotEngaged_DoesNotSeeDraft()
    {
        var teacher = new UserContext(Guid.NewGuid(), UserRole.Teacher);
        var memberships = new Mock<IMembershipReader>();
        memberships
            .Setup(m => m.IsActiveStudentAsync(teacher.UserId, Offering, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var policy = new ContentAccessPolicy(memberships.Object);

        var canView = await policy.CanViewAsync(teacher, Offering, ContentState.Draft);

        Assert.That(canView, Is.False);
    }
}

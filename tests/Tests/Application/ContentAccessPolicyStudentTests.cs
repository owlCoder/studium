using Application.Access;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// US-09: student vidi samo objavljen sadržaj izvođenja na kome je upisan.
/// </summary>
[TestFixture]
public sealed class ContentAccessPolicyStudentTests
{
    private static readonly Guid Offering = Guid.NewGuid();
    private static readonly UserContext Student = new(Guid.NewGuid(), UserRole.Student);

    private static (ContentAccessPolicy Policy, Mock<IMembershipReader> Memberships) Create(bool enrolled)
    {
        var memberships = new Mock<IMembershipReader>();
        memberships
            .Setup(m => m.IsActiveStudentAsync(Student.UserId, Offering, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enrolled);
        return (new ContentAccessPolicy(memberships.Object), memberships);
    }

    [TestCase(ContentState.Published, true, true)]
    [TestCase(ContentState.Published, false, false)]
    [TestCase(ContentState.Draft, true, false)]
    [TestCase(ContentState.Draft, false, false)]
    [TestCase(ContentState.Withdrawn, true, false)]
    [TestCase(ContentState.Withdrawn, false, false)]
    public async Task Student_StateAndEnrollment(ContentState state, bool enrolled, bool expected)
    {
        var (policy, _) = Create(enrolled);

        var canView = await policy.CanViewAsync(Student, Offering, state);

        Assert.That(canView, Is.EqualTo(expected));
    }

    [Test]
    public async Task Student_Draft_DoesNotEvenCheckEnrollment()
    {
        var (policy, memberships) = Create(enrolled: true);

        await policy.CanViewAsync(Student, Offering, ContentState.Draft);

        memberships.Verify(
            m => m.IsActiveStudentAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task InvalidUser_SeesNothing()
    {
        var (policy, _) = Create(enrolled: true);

        var canView = await policy.CanViewAsync(new UserContext(Guid.Empty, UserRole.Student), Offering, ContentState.Published);

        Assert.That(canView, Is.False);
    }

    [Test]
    public async Task EmptyOffering_SeesNothing()
    {
        var (policy, _) = Create(enrolled: true);

        var canView = await policy.CanViewAsync(Student, Guid.Empty, ContentState.Published);

        Assert.That(canView, Is.False);
    }

    [Test]
    public async Task UnknownState_SeesNothing()
    {
        var (policy, _) = Create(enrolled: true);

        var canView = await policy.CanViewAsync(Student, Offering, (ContentState)99);

        Assert.That(canView, Is.False);
    }
}

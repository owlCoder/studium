using Domain.Enrollments;
using Domain.Offerings;
using NUnit.Framework;

namespace Tests.Domain.Enrollments;

[TestFixture]
public sealed class MembershipTests

{
    [Test]
    public void NovoClanstvo_JeAktivno()
    {
        var membership = new Membership(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        Assert.That(membership.IsActive, Is.True);
    }

    [Test]
    public void Terminate_MenjaStatusUPrekinuto()
    {
        var membership = new Membership(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        membership.Terminate();

        Assert.Multiple(() =>
        {
            Assert.That(membership.Status, Is.EqualTo(MembershipStatus.Terminated));
            Assert.That(membership.IsActive, Is.False);
        });
    }
    [Test] // Prekid ne briše članstvo: student i izvođenje ostaju zapisani.
    public void Terminate_WhenCalled_KeepsStudentAndOffering()
    {
        // Arrange
        var studentId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        var membership = new Membership(Guid.NewGuid(), studentId, offeringId);

        // Act
        membership.Terminate();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(membership.StudentId, Is.EqualTo(studentId));
            Assert.That(membership.OfferingId, Is.EqualTo(offeringId));
        });
    }

}


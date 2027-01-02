using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Staff;
using NUnit.Framework;

namespace Tests.Domain.Staff;

[TestFixture]
public sealed class TeachingAssignmentTests
{
    [Test]
    public void Constructor_WhenCreated_IsActiveWithGivenRole()
    {
        // Act
        var assignment = new TeachingAssignment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Responsibility.Teacher);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(assignment.IsActive, Is.True);
            Assert.That(assignment.Responsibility, Is.EqualTo(Responsibility.Teacher));
            Assert.That(assignment.RemovedBy, Is.EqualTo(Guid.Empty));
        });
    }

    [Test] // Podrazumevani objekat je prazan, a ne null, i nema stvarnu ulogu.
    public void DefaultConstructor_WhenCreated_HasEmptyIdAndUnknownRole()
    {
        // Act
        var assignment = new TeachingAssignment();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(assignment.Id, Is.EqualTo(Guid.Empty));
            Assert.That(assignment.Responsibility, Is.EqualTo(Responsibility.Unknown));
            Assert.That(assignment.IsActive, Is.True);
        });
    }


    [Test]
    public void Constructor_WhenRemovedByIsGiven_IsNotActive()
    {
        // Arrange
        var removedAt = new DateTimeOffset(2026, 10, 1, 8, 0, 0, TimeSpan.Zero);

        // Act
        var assignment = new TeachingAssignment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Responsibility.Assistant, Guid.NewGuid(), removedAt);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(assignment.IsActive, Is.False);
            Assert.That(assignment.RemovedAt, Is.EqualTo(removedAt));
        });
    }

}


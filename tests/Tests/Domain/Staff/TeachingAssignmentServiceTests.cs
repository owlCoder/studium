using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Staff;
using NUnit.Framework;

namespace Tests.Domain.Staff;

[TestFixture]
public sealed class TeachingAssignmentServiceTests
{
    private static readonly DateTimeOffset RemovedAt = new(2026, 10, 1, 8, 0, 0, TimeSpan.Zero);

    private readonly TeachingAssignmentService _service = new();

    private static TeachingAssignment NewAssignment() => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Responsibility.Assistant);

    [Test] // US-7.2: uklonjen saradnik se ne briše, nego se zapisuje ko i kada ga je uklonio.
    public void Remove_WhenActive_ReturnsRemovedCopyAndKeepsOriginal()
    {
        // Arrange
        var assignment = NewAssignment();
        var removedBy = Guid.NewGuid();


        // Act
        var result = _service.Remove(assignment, removedBy, RemovedAt);


        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Error, Is.Empty);
            Assert.That(result.Value, Has.Property("Id").EqualTo(assignment.Id));
            Assert.That(result.Value, Has.Property("IsActive").False);
            Assert.That(result.Value, Has.Property("RemovedBy").EqualTo(removedBy));
            Assert.That(result.Value, Has.Property("RemovedAt").EqualTo(RemovedAt));
            Assert.That(assignment.IsActive, Is.True);
        });
    }

    [Test] // Negativan scenario: drugo uklanjanje nije dozvoljeno.
    public void Remove_WhenAlreadyRemoved_ReturnsAlreadyRemoved()
    {
        // Arrange
        var removed = ValueOf(_service.Remove(NewAssignment(), Guid.NewGuid(), RemovedAt));

        // Act
        var result = _service.Remove(removed, Guid.NewGuid(), RemovedAt.AddDays(1));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(TeachingAssignmentErrorCodes.AlreadyRemoved));
            Assert.That(result.Value, Has.Property("Id").EqualTo(Guid.Empty));
        });


    }

    [Test] // Negativan scenario: mora biti poznato ko uklanja saradnika.
    public void Remove_WhenRemovedByIsEmpty_ReturnsRemovedByRequired()
    {
        // Act
        var result = _service.Remove(NewAssignment(), Guid.Empty, RemovedAt);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(TeachingAssignmentErrorCodes.RemovedByRequired));
        });
    }

    [Test] // Granični slučaj: prazno angažovanje vraća podrazumevani objekat umesto izuzetka.
    public void Remove_WhenAssignmentIsEmpty_ReturnsInvalidAssignment()
    {
        // Act
        var result = _service.Remove(new TeachingAssignment(), Guid.NewGuid(), RemovedAt);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(TeachingAssignmentErrorCodes.InvalidAssignment));
            Assert.That(result.Value, Has.Property("Id").EqualTo(Guid.Empty));
        });

    }

    [Test]
    public void PromoteToResponsible_WhenActive_ReturnsResponsibleTeacher()
    {

        // Arrange
        var assignment = NewAssignment();

        // Act
        var result = _service.PromoteToResponsible(assignment);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value, Has.Property("Responsibility").EqualTo(Responsibility.ResponsibleTeacher));
            Assert.That(assignment.Responsibility, Is.EqualTo(Responsibility.Assistant));
        });
    }

    [Test] // Negativan scenario: uklonjeno angažovanje se ne menja.
    public void PromoteToResponsible_WhenRemoved_ReturnsAlreadyRemoved()
    {
        // Arrange
        var removed = ValueOf(_service.Remove(NewAssignment(), Guid.NewGuid(), RemovedAt));

        // Act
        var result = _service.PromoteToResponsible(removed);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(TeachingAssignmentErrorCodes.AlreadyRemoved));
        });

    }

    // Vrednost uspešnog rezultata; ako je nema, prazno angažovanje (bez null).
    private static TeachingAssignment ValueOf(global::Domain.Common.Result<TeachingAssignment> result) =>
        result.Value is TeachingAssignment value ? value : new TeachingAssignment();
}

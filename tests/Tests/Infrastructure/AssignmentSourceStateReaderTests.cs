using Application.Access;
using Application.Assignments;
using Application.Notifications;
using Domain.Assignments;
using Domain.Notifications;
using Infrastructure.Notifications;
using Moq;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// ST-017, US-04: otvaranje obaveštenja o zadatku čita stanje pravog zadatka (ST-011),
/// a ostale vrste izvora prepušta drugom čitaču.
/// </summary>
[TestFixture]
public sealed class AssignmentSourceStateReaderTests
{
    private static readonly Guid Offering = Guid.NewGuid();

    private static Assignment Draft(Guid id) =>
        Assignment.CreateDraft(
            id,
            Offering,
            "Domaći zadatak 1",
            "Opis",
            "Uputstvo",
            new DateTimeOffset(2027, 1, 20, 23, 59, 0, TimeSpan.FromHours(1))).Value!;

    [Test]
    public async Task PublishedAssignment_ReturnsPublishedWithOffering()
    {
        // Arrange
        var id = Guid.NewGuid();
        var assignment = Draft(id);
        Assert.That(assignment.Publish(), Is.Null);
        var assignments = new Mock<IAssignmentRepository>();
        assignments.Setup(r => r.FindAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(assignment);
        var reader = new AssignmentSourceStateReader(assignments.Object, new InMemorySourceStateReader());

        // Act
        var state = await reader.GetAsync(new SourceReference(SourceType.Assignment, id));

        // Assert
        Assert.That(state, Is.EqualTo(new SourceState(Offering, ContentState.Published)));
    }

    [Test]
    public async Task DraftAssignment_ReturnsDraft()
    {
        // Arrange
        var id = Guid.NewGuid();
        var assignments = new Mock<IAssignmentRepository>();
        assignments.Setup(r => r.FindAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(Draft(id));
        var reader = new AssignmentSourceStateReader(assignments.Object, new InMemorySourceStateReader());

        // Act
        var state = await reader.GetAsync(new SourceReference(SourceType.Assignment, id));

        // Assert
        Assert.That(state, Is.EqualTo(new SourceState(Offering, ContentState.Draft)));
    }

    [Test]
    public async Task MissingAssignment_ReturnsNoSource()
    {
        // Arrange
        var id = Guid.NewGuid();
        var assignments = new Mock<IAssignmentRepository>();
        assignments.Setup(r => r.FindAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync((Assignment?)null);
        var reader = new AssignmentSourceStateReader(assignments.Object, new InMemorySourceStateReader());

        // Act
        var state = await reader.GetAsync(new SourceReference(SourceType.Assignment, id));

        // Assert
        Assert.That(state, Is.Null);
    }

    [Test]
    public async Task MaterialSource_IsReadFromOtherReader_WithoutAskingAssignments()
    {
        // Arrange
        var material = new SourceReference(SourceType.Material, Guid.NewGuid());
        var other = new InMemorySourceStateReader();
        other.Set(material, new SourceState(Offering, ContentState.Withdrawn));
        var assignments = new Mock<IAssignmentRepository>();
        var reader = new AssignmentSourceStateReader(assignments.Object, other);

        // Act
        var state = await reader.GetAsync(material);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(state, Is.EqualTo(new SourceState(Offering, ContentState.Withdrawn)));
            assignments.Verify(
                r => r.FindAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
                Times.Never);
        });
    }
}

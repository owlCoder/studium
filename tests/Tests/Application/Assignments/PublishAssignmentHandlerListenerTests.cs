using Application.Assignments;
using Domain.Assignments;
using Infrastructure.Assignments;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Assignments;

/// <summary>
/// ST-017, US-08 (uz saglasnost ST-011): objava zadatka javlja slušaocu
/// (npr. obaveštenjima) samo kada je objava uspela, a ishod objave ostaje isti.
/// </summary>
[TestFixture]
public sealed class PublishAssignmentHandlerListenerTests
{
    private static readonly Guid Offering = Guid.NewGuid();

    private static Assignment Draft(bool complete) =>
        Assignment.CreateDraft(
            Guid.NewGuid(),
            Offering,
            "Domaći zadatak 1",
            complete ? "Opis zadatka" : null,
            complete ? "Uputstvo za izradu" : null,
            complete ? new DateTimeOffset(2027, 1, 20, 23, 59, 0, TimeSpan.FromHours(1)) : null).Value!;

    private static Mock<IAssignmentPublicationAccess> Access(bool allowed)
    {
        var access = new Mock<IAssignmentPublicationAccess>();
        access
            .Setup(a => a.CanPublishAsync(Offering, It.IsAny<CancellationToken>()))
            .ReturnsAsync(allowed);
        return access;
    }

    [Test]
    public async Task SuccessfulPublish_NotifiesListenerOnce()
    {
        // Arrange
        var repository = new InMemoryAssignmentDraftWriter();
        var assignment = Draft(complete: true);
        await repository.SaveAsync(assignment);
        var listener = new Mock<IAssignmentPublishedListener>();
        var handler = new PublishAssignmentHandler(repository, Access(allowed: true).Object, listener.Object);

        // Act
        var result = await handler.HandleAsync(assignment.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        listener.Verify(
            l => l.AssignmentPublishedAsync(assignment.Id, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task IncompleteDraft_IsNotPublished_AndListenerIsNotCalled()
    {
        // Arrange
        var repository = new InMemoryAssignmentDraftWriter();
        var assignment = Draft(complete: false);
        await repository.SaveAsync(assignment);
        var listener = new Mock<IAssignmentPublishedListener>();
        var handler = new PublishAssignmentHandler(repository, Access(allowed: true).Object, listener.Object);

        // Act
        var result = await handler.HandleAsync(assignment.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        listener.Verify(
            l => l.AssignmentPublishedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task WithoutPermission_ListenerIsNotCalled()
    {
        // Arrange
        var repository = new InMemoryAssignmentDraftWriter();
        var assignment = Draft(complete: true);
        await repository.SaveAsync(assignment);
        var listener = new Mock<IAssignmentPublishedListener>();
        var handler = new PublishAssignmentHandler(repository, Access(allowed: false).Object, listener.Object);

        // Act
        var result = await handler.HandleAsync(assignment.Id);

        // Assert
        Assert.That(result.IsSuccess, Is.False);
        listener.Verify(
            l => l.AssignmentPublishedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task OldConstructor_StillPublishes()
    {
        // Arrange
        var repository = new InMemoryAssignmentDraftWriter();
        var assignment = Draft(complete: true);
        await repository.SaveAsync(assignment);
        var handler = new PublishAssignmentHandler(repository, Access(allowed: true).Object);

        // Act
        var result = await handler.HandleAsync(assignment.Id);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(assignment.Status, Is.EqualTo(AssignmentStatus.Published));
        });
    }
}

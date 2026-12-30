using Application.Access;
using Application.Notifications;
using Domain.Common;
using Domain.Notifications;
using Infrastructure.Notifications;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-017, sprint 3 US-04: kada skladište obaveštenja ne radi, označavanje i otvaranje
/// vraćaju "nije dostupno" (Unavailable), a ne "nije pronađeno", i ništa ne menjaju.
/// </summary>
[TestFixture]
public sealed class NotificationStoreUnavailableHandlerTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();

    private static Mock<INotificationStoreStatus> Status(bool works)
    {
        var status = new Mock<INotificationStoreStatus>();
        status.Setup(s => s.CheckAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(works ? Result.Success() : Result.Failure("Fajl sa obaveštenjima je oštećen."));
        return status;
    }

    private static Notification CreateNotification(Guid recipientId, SourceReference source) =>
        Notification.Create(
            Guid.NewGuid(),
            recipientId,
            NotificationEventType.ContentPublished,
            source,
            "Objavljen novi materijal",
            $"content-published:{Guid.NewGuid()}",
            new DateTimeOffset(2026, 12, 29, 12, 0, 0, TimeSpan.Zero)).Value!;

    /// <summary>Lažna pravila: student vidi objavljen sadržaj svog izvođenja.</summary>
    private sealed class AllowPublished : IContentAccessPolicy
    {
        public Task<bool> CanViewAsync(
            UserContext user, Guid offeringId, ContentState state, CancellationToken cancellationToken = default) =>
            Task.FromResult(state == ContentState.Published && offeringId == OfferingId);
    }

    [Test]
    public async Task MarkRead_StoreNotWorking_ReturnsUnavailableWithoutReading()
    {
        // Arrange
        var reader = new Mock<INotificationReader>();
        var writer = new Mock<INotificationWriter>();
        var handler = new MarkNotificationReadHandler(reader.Object, writer.Object, Status(works: false).Object);

        // Act
        var result = await handler.HandleAsync(Guid.NewGuid(), Guid.NewGuid());

        // Assert
        Assert.That(result, Is.EqualTo(MarkNotificationReadResult.Unavailable));
        reader.Verify(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        writer.Verify(w => w.SaveAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task MarkRead_StoreWorks_MissingNotification_StillNotFound()
    {
        // Arrange
        var store = new InMemoryNotificationRepository();
        var handler = new MarkNotificationReadHandler(store, store, Status(works: true).Object);

        // Act
        var result = await handler.HandleAsync(Guid.NewGuid(), Guid.NewGuid());

        // Assert
        Assert.That(result, Is.EqualTo(MarkNotificationReadResult.NotFound));
    }

    [Test]
    public async Task Open_StoreNotWorking_ReturnsUnavailableAndDoesNotMarkRead()
    {
        // Arrange
        var store = new InMemoryNotificationRepository();
        var sources = new InMemorySourceStateReader();
        var student = new UserContext(Guid.NewGuid(), UserRole.Student);
        var material = new SourceReference(SourceType.Material, Guid.NewGuid());
        sources.Set(material, new SourceState(OfferingId, ContentState.Published));
        var notification = CreateNotification(student.UserId, material);
        await store.AddAsync(notification);
        var handler = new OpenNotificationHandler(store, store, sources, new AllowPublished(), Status(works: false).Object);

        // Act
        var result = await handler.HandleAsync(notification.Id, student);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(OpenNotificationOutcome.Unavailable));
            Assert.That(result.Message, Is.EqualTo(MyNotificationsResult.UnavailableMessage));
            Assert.That(result.Source, Is.Null);
            Assert.That(notification.IsRead, Is.False);
        });
    }

    [Test]
    public async Task Open_StoreWorks_OpensSource()
    {
        // Arrange
        var store = new InMemoryNotificationRepository();
        var sources = new InMemorySourceStateReader();
        var student = new UserContext(Guid.NewGuid(), UserRole.Student);
        var material = new SourceReference(SourceType.Material, Guid.NewGuid());
        sources.Set(material, new SourceState(OfferingId, ContentState.Published));
        var notification = CreateNotification(student.UserId, material);
        await store.AddAsync(notification);
        var handler = new OpenNotificationHandler(store, store, sources, new AllowPublished(), Status(works: true).Object);

        // Act
        var result = await handler.HandleAsync(notification.Id, student);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(OpenNotificationOutcome.Opened));
            Assert.That(result.Source, Is.EqualTo(material));
        });
    }
}

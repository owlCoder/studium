using Moq;
using NUnit.Framework;
using Application.Notifications;
using Domain.Common;
using Domain.Notifications;

namespace Tests.Application;

[TestFixture]
public sealed class ListMyNotificationsHandlerTests
{
    private static Notification CreateNotification(Guid recipientId, string summary, DateTimeOffset createdAt) =>
        Notification.Create(
            Guid.NewGuid(),
            recipientId,
            NotificationEventType.ContentPublished,
            new SourceReference(SourceType.Material, Guid.NewGuid()),
            summary,
            $"content-published:{Guid.NewGuid()}",
            createdAt).Value!;

    [Test]
    public async Task HandleAsync_ReturnsOnlyRecipientsNotifications()
    {
        var me = Guid.NewGuid();
        var someoneElse = Guid.NewGuid();
        IReadOnlyList<Notification> stored = new[]
        {
            CreateNotification(me, "Moje", new DateTimeOffset(2026, 11, 10, 9, 0, 0, TimeSpan.Zero)),
            CreateNotification(someoneElse, "Tudje", new DateTimeOffset(2026, 11, 10, 10, 0, 0, TimeSpan.Zero))
        };
        var reader = new Mock<INotificationReader>();
        reader.Setup(x => x.ListForRecipientAsync(me, It.IsAny<CancellationToken>()))
            .ReturnsAsync(stored);

        var result = await new ListMyNotificationsHandler(reader.Object).HandleAsync(me);

        Assert.That(result.Items.Select(x => x.Summary), Is.EqualTo(new[] { "Moje" }));
        reader.Verify(x => x.ListForRecipientAsync(me, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_SortsNewestFirst()
    {
        var me = Guid.NewGuid();
        IReadOnlyList<Notification> stored = new[]
        {
            CreateNotification(me, "Starije", new DateTimeOffset(2026, 11, 8, 9, 0, 0, TimeSpan.Zero)),
            CreateNotification(me, "Najnovije", new DateTimeOffset(2026, 11, 10, 9, 0, 0, TimeSpan.Zero)),
            CreateNotification(me, "Srednje", new DateTimeOffset(2026, 11, 9, 9, 0, 0, TimeSpan.Zero))
        };
        var reader = new Mock<INotificationReader>();
        reader.Setup(x => x.ListForRecipientAsync(me, It.IsAny<CancellationToken>()))
            .ReturnsAsync(stored);

        var result = await new ListMyNotificationsHandler(reader.Object).HandleAsync(me);

        Assert.That(result.Items.Select(x => x.Summary), Is.EqualTo(new[] { "Najnovije", "Srednje", "Starije" }));
    }

    [Test]
    public async Task HandleAsync_ReturnsEmptyListWhenThereAreNoNotifications()
    {
        var me = Guid.NewGuid();
        var reader = new Mock<INotificationReader>();
        reader.Setup(x => x.ListForRecipientAsync(me, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Notification>());

        var result = await new ListMyNotificationsHandler(reader.Object).HandleAsync(me);

        Assert.Multiple(() =>
        {
            Assert.That(result.Items, Is.Empty);
            Assert.That(result.UnreadCount, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task HandleAsync_EmptyRecipient_ReturnsEmptyListWithoutException()
    {
        var reader = new Mock<INotificationReader>();

        var result = await new ListMyNotificationsHandler(reader.Object).HandleAsync(Guid.Empty);

        Assert.That(result.Items, Is.Empty);
        reader.Verify(x => x.ListForRecipientAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_CountsOnlyUnread()
    {
        var me = Guid.NewGuid();
        var read = CreateNotification(me, "Procitano", new DateTimeOffset(2026, 11, 8, 9, 0, 0, TimeSpan.Zero));
        read.MarkAsRead();
        IReadOnlyList<Notification> stored = new[]
        {
            read,
            CreateNotification(me, "Novo 1", new DateTimeOffset(2026, 11, 9, 9, 0, 0, TimeSpan.Zero)),
            CreateNotification(me, "Novo 2", new DateTimeOffset(2026, 11, 10, 9, 0, 0, TimeSpan.Zero))
        };
        var reader = new Mock<INotificationReader>();
        reader.Setup(x => x.ListForRecipientAsync(me, It.IsAny<CancellationToken>()))
            .ReturnsAsync(stored);

        var result = await new ListMyNotificationsHandler(reader.Object).HandleAsync(me);

        Assert.Multiple(() =>
        {
            Assert.That(result.Items, Has.Count.EqualTo(3));
            Assert.That(result.UnreadCount, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task HandleAsync_StoreNotWorking_ReturnsUnavailable_NotEmptyList()
    {
        // Arrange
        var me = Guid.NewGuid();
        var reader = new Mock<INotificationReader>();
        var status = new Mock<INotificationStoreStatus>();
        status.Setup(x => x.CheckAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure("Fajl sa obaveštenjima nije ispravan JSON."));

        // Act
        var result = await new ListMyNotificationsHandler(reader.Object, status.Object).HandleAsync(me);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsAvailable, Is.False);
            Assert.That(result.Error, Is.EqualTo(MyNotificationsResult.UnavailableMessage));
            Assert.That(result.Items, Is.Empty);
        });
        reader.Verify(x => x.ListForRecipientAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_StoreWorks_NoNotifications_IsAvailableEmptyList()
    {
        // Arrange
        var me = Guid.NewGuid();
        var reader = new Mock<INotificationReader>();
        reader.Setup(x => x.ListForRecipientAsync(me, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Notification>());
        var status = new Mock<INotificationStoreStatus>();
        status.Setup(x => x.CheckAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        // Act
        var result = await new ListMyNotificationsHandler(reader.Object, status.Object).HandleAsync(me);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsAvailable, Is.True);
            Assert.That(result.Error, Is.Empty);
            Assert.That(result.Items, Is.Empty);
            Assert.That(result.UnreadCount, Is.EqualTo(0));
        });
    }
}

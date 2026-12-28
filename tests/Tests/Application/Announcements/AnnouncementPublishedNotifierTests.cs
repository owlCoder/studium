using Application.Announcements;
using Application.Notifications;
using Domain.Announcements;
using Infrastructure.Notifications;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Announcements;

[TestFixture]
public sealed class AnnouncementPublishedNotifierTests
{
    private static readonly Guid Ers = Guid.NewGuid();
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Bojan = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private InMemoryNotificationRepository _notifications = new();

    [SetUp]
    public void SetUp()
    {
        _notifications = new InMemoryNotificationRepository();
    }

    private AnnouncementPublishedNotifier Notifier(Announcement announcement)
    {
        var announcements = new Mock<IAnnouncementRepository>();
        announcements.Setup(a => a.FindByIdAsync(announcement.Id, It.IsAny<CancellationToken>())).ReturnsAsync(announcement);
        var recipients = new Mock<INotificationRecipientReader>();
        recipients.Setup(r => r.ListActiveStudentsAsync(Ers, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { Ana, Bojan });
        return new AnnouncementPublishedNotifier(announcements.Object, recipients.Object, new RecordNotificationHandler(_notifications, TimeProvider.System));
    }

    private static Announcement InState(AnnouncementState state, DateTimeOffset publishedAt) =>
        Announcement.Restore(Guid.NewGuid(), Ers, Guid.NewGuid(), "Vežbe u petak", "Sala 5", state, Now, publishedAt, Now);

    [Test]
    public async Task HandleAsync_KadaJeObjavljeno_PraviTacnoJednoObavestenjePoStudentu()
    {
        // Arrange
        var published = InState(AnnouncementState.Published, Now);
        var notifier = Notifier(published);

        // Act: ista objava dva puta
        var first = await notifier.HandleAsync(published.Id);
        var second = await notifier.HandleAsync(published.Id);
        var forAna = await _notifications.ListForRecipientAsync(Ana);
        var forBojan = await _notifications.ListForRecipientAsync(Bojan);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(first.IsSuccess, Is.True);
            Assert.That(second.IsSuccess, Is.True);
            Assert.That(forAna.Count, Is.EqualTo(1));
            Assert.That(forBojan.Count, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task HandleAsync_KadaJeNacrt_VracaNotPublished_INistaNeSalje()
    {
        // Arrange
        var draft = InState(AnnouncementState.Draft, default);

        // Act
        var result = await Notifier(draft).HandleAsync(draft.Id);
        var forAna = await _notifications.ListForRecipientAsync(Ana);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Error, Is.EqualTo(AnnouncementNotificationErrorCodes.NotPublished));
            Assert.That(forAna, Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_KadaJePovuceno_VracaNotPublished_INistaNeSalje()
    {
        // Arrange
        var withdrawn = InState(AnnouncementState.Withdrawn, Now);

        // Act
        var result = await Notifier(withdrawn).HandleAsync(withdrawn.Id);
        var forAna = await _notifications.ListForRecipientAsync(Ana);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Error, Is.EqualTo(AnnouncementNotificationErrorCodes.NotPublished));
            Assert.That(forAna, Is.Empty);
        });
    }
}

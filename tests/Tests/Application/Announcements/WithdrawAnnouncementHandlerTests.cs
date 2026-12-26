using Application.Announcements;
using Domain.Announcements;
using Domain.Common;
using Moq;
using NUnit.Framework;
using Tests.Application.Activities;

namespace Tests.Application.Announcements;

[TestFixture]
public sealed class WithdrawAnnouncementHandlerTests
{
    private static readonly DateTimeOffset Created = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Published = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 14, 30, 0, TimeSpan.Zero);
    private static readonly Guid Teacher = Guid.NewGuid();

    private List<Announcement> _saved = new();
    private Mock<IAnnouncementRepository> _repository = new();

    private WithdrawAnnouncementHandler CreateHandler(Announcement existing) =>
        CreateHandler(existing, Result.Success());

    private WithdrawAnnouncementHandler CreateHandler(Announcement existing, Result access)
    {
        _saved = new List<Announcement>();
        _repository = new Mock<IAnnouncementRepository>();
        _repository.Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _repository.Setup(r => r.UpdateAsync(It.IsAny<Announcement>(), It.IsAny<CancellationToken>()))
            .Callback<Announcement, CancellationToken>((announcement, _) => _saved.Add(announcement))
            .ReturnsAsync(Result.Success());
        var announcementAccess = new Mock<IAnnouncementAccess>();
        announcementAccess.Setup(a => a.CanPublishAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(access);
        return new WithdrawAnnouncementHandler(_repository.Object, announcementAccess.Object, new FixedTimeProvider(Now));
    }

    private static Announcement PublishedAnnouncement() =>
        Announcement.Restore(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Kolokvijum", "Sala 3", AnnouncementState.Published, Created, Published, Published);

    [Test] // Povlačenje ne briše zapis, samo menja stanje
    public async Task HandleAsync_WhenPublished_SavesWithdrawnWithoutDeletingRecord()
    {
        // Arrange
        var published = PublishedAnnouncement();
        var handler = CreateHandler(published);

        // Act
        var result = await handler.HandleAsync(Teacher, published.Id);

        // Assert
        var saved = _saved.Single();
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(saved.Id, Is.EqualTo(published.Id));
            Assert.That(saved.State, Is.EqualTo(AnnouncementState.Withdrawn));
            Assert.That(saved.Title, Is.EqualTo(published.Title));
            Assert.That(saved.PublishedAt, Is.EqualTo(Published));
        });
    }

    [Test]
    public async Task HandleAsync_WhenDraft_ReturnsOnlyPublishedCanBeWithdrawnAndSavesNothing()
    {
        // Arrange
        var draft = Announcement.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Kolokvijum", "Sala 3", Created);
        var handler = CreateHandler(draft);

        // Act
        var result = await handler.HandleAsync(Teacher, draft.Id);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Error, Is.EqualTo(AnnouncementErrorCodes.OnlyPublishedCanBeWithdrawn));
            Assert.That(_saved, Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_WhenUserHasNoPublishRight_ReturnsAccessDeniedAndSavesNothing()
    {
        // Arrange
        var published = PublishedAnnouncement();
        var handler = CreateHandler(published, Result.Failure(AnnouncementAccessErrorCodes.AccessDenied));

        // Act
        var result = await handler.HandleAsync(Teacher, published.Id);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Error, Is.EqualTo(AnnouncementAccessErrorCodes.AccessDenied));
            Assert.That(_saved, Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_WhenAnnouncementDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var handler = CreateHandler(new Announcement());

        // Act
        var result = await handler.HandleAsync(Teacher, Guid.NewGuid());

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Error, Is.EqualTo(AnnouncementRepositoryErrorCodes.NotFound));
            Assert.That(_saved, Is.Empty);
        });
    }
}

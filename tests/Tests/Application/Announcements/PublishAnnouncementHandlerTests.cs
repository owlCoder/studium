using Application.Announcements;
using Domain.Announcements;
using Domain.Common;
using Moq;
using NUnit.Framework;
using Tests.Application.Activities;

namespace Tests.Application.Announcements;

[TestFixture]
public sealed class PublishAnnouncementHandlerTests
{
    private static readonly DateTimeOffset Created = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset FirstPublished = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 14, 30, 0, TimeSpan.Zero);
    private static readonly Guid Teacher = Guid.NewGuid();

    private List<Announcement> _saved = new();
    private Mock<IAnnouncementRepository> _repository = new();

    private PublishAnnouncementHandler CreateHandler(Announcement existing) =>
        CreateHandler(existing, Result.Success());

    private PublishAnnouncementHandler CreateHandler(Announcement existing, Result access)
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
        return new PublishAnnouncementHandler(_repository.Object, announcementAccess.Object, new FixedTimeProvider(Now));
    }

    private static Announcement InState(AnnouncementState state) =>
        Announcement.Restore(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Kolokvijum", "Sala 3", state, Created, FirstPublished, FirstPublished);

    [Test]
    public async Task HandleAsync_WhenDraft_SavesPublishedWithPublishTime()
    {
        // Arrange
        var draft = Announcement.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Kolokvijum", "Sala 3", Created);
        var handler = CreateHandler(draft);

        // Act
        var result = await handler.HandleAsync(Teacher, draft.Id);

        // Assert
        var saved = _saved.Single();
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(saved.Id, Is.EqualTo(draft.Id));
            Assert.That(saved.State, Is.EqualTo(AnnouncementState.Published));
            Assert.That(saved.PublishedAt, Is.EqualTo(Now));
        });
    }

    [Test] // Ponovljena potvrda objave ne pravi duplikat
    public async Task HandleAsync_WhenAlreadyPublished_DoesNotCreateDuplicateAndKeepsPublishTime()
    {
        // Arrange
        var published = InState(AnnouncementState.Published);
        var handler = CreateHandler(published);

        // Act
        var result = await handler.HandleAsync(Teacher, published.Id);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(_saved.Single().Id, Is.EqualTo(published.Id));
            Assert.That(_saved.Single().PublishedAt, Is.EqualTo(FirstPublished));
        });
        _repository.Verify(r => r.AddAsync(It.IsAny<Announcement>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_WhenWithdrawn_ReturnsOnlyDraftCanBePublishedAndSavesNothing()
    {
        // Arrange
        var withdrawn = InState(AnnouncementState.Withdrawn);
        var handler = CreateHandler(withdrawn);

        // Act
        var result = await handler.HandleAsync(Teacher, withdrawn.Id);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Error, Is.EqualTo(AnnouncementErrorCodes.OnlyDraftCanBePublished));
            Assert.That(_saved, Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_WhenUserHasNoPublishRight_ReturnsAccessDeniedAndSavesNothing()
    {
        // Arrange
        var draft = Announcement.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Kolokvijum", "Sala 3", Created);
        var handler = CreateHandler(draft, Result.Failure(AnnouncementAccessErrorCodes.AccessDenied));

        // Act
        var result = await handler.HandleAsync(Teacher, draft.Id);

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

using Domain.Announcements;
using NUnit.Framework;

namespace Tests.Domain.Announcements;

[TestFixture]
public sealed class AnnouncementPublicationTests
{
    private static readonly DateTimeOffset Created = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset PublishedAt = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 14, 30, 0, TimeSpan.Zero);

    private static readonly AnnouncementPublication Publication = new();

    private static Announcement Draft() =>
        Announcement.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Kolokvijum", "Sala 3", Created);

    private static Announcement InState(AnnouncementState state) =>
        Announcement.Restore(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Kolokvijum", "Sala 3", state, Created, PublishedAt, PublishedAt);

    [Test] // Dozvoljen prelaz: Nacrt → Objavljeno
    public void Publish_WhenDraft_SetsPublishedStateAndPublishTime()
    {
        // Arrange
        var draft = Draft();

        // Act
        var result = Publication.Publish(draft, Now);

        // Assert
        var published = result.Value is Announcement value ? value : new Announcement();
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(published.State, Is.EqualTo(AnnouncementState.Published));
            Assert.That(published.PublishedAt, Is.EqualTo(Now));
            Assert.That(published.CreatedAt, Is.EqualTo(Created));
            Assert.That(published.Validate().IsSuccess, Is.True);
        });
    }

    [Test] // Ponovljena objava ne pravi duplikat i ne menja vreme objave
    public void Publish_WhenAlreadyPublished_KeepsOriginalPublishTime()
    {
        // Arrange
        var published = InState(AnnouncementState.Published);

        // Act
        var result = Publication.Publish(published, Now);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value is Announcement kept && kept.Id == published.Id, Is.True);
            Assert.That(result.Value is Announcement same && same.PublishedAt == PublishedAt, Is.True);
        });
    }

    [Test] // Zabranjen prelaz: Povučeno → Objavljeno
    public void Publish_WhenWithdrawn_ReturnsOnlyDraftCanBePublished()
    {
        // Arrange
        var withdrawn = InState(AnnouncementState.Withdrawn);

        // Act
        var result = Publication.Publish(withdrawn, Now);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(AnnouncementErrorCodes.OnlyDraftCanBePublished));
            Assert.That(AnnouncementPublication.MessageFor(result.Error), Is.Not.Empty);
        });
    }

    [Test] // Dozvoljen prelaz: Objavljeno → Povučeno, zapis ostaje
    public void Withdraw_WhenPublished_KeepsRecordDataAndPublishTime()
    {
        // Arrange
        var published = InState(AnnouncementState.Published);

        // Act
        var result = Publication.Withdraw(published, Now);

        // Assert
        var withdrawn = result.Value is Announcement value ? value : new Announcement();
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(withdrawn.State, Is.EqualTo(AnnouncementState.Withdrawn));
            Assert.That(withdrawn.Id, Is.EqualTo(published.Id));
            Assert.That(withdrawn.Title, Is.EqualTo(published.Title));
            Assert.That(withdrawn.PublishedAt, Is.EqualTo(PublishedAt));
            Assert.That(withdrawn.UpdatedAt, Is.EqualTo(Now));
            Assert.That(withdrawn.Validate().IsSuccess, Is.True);
        });
    }

    [Test] // Zabranjen prelaz: Nacrt → Povučeno
    public void Withdraw_WhenDraft_ReturnsOnlyPublishedCanBeWithdrawn()
    {
        // Arrange
        var draft = Draft();

        // Act
        var result = Publication.Withdraw(draft, Now);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(AnnouncementErrorCodes.OnlyPublishedCanBeWithdrawn));
        });
    }

    [Test] // Zabranjen prelaz: Povučeno → Povučeno
    public void Withdraw_WhenAlreadyWithdrawn_ReturnsOnlyPublishedCanBeWithdrawn()
    {
        // Arrange
        var withdrawn = InState(AnnouncementState.Withdrawn);

        // Act
        var result = Publication.Withdraw(withdrawn, Now);

        // Assert
        Assert.That(result.Error, Is.EqualTo(AnnouncementErrorCodes.OnlyPublishedCanBeWithdrawn));
    }
}

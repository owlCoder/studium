using Application.Notifications;
using Domain.Notifications;
using Infrastructure.Notifications;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class ReviewPublishedNotifierTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    /// <summary>Lažni sat koji uvek vraća isto vreme.</summary>
    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;
        public FixedTimeProvider(DateTimeOffset now) => _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
    }

    private InMemoryNotificationRepository _repository = null!;
    private ReviewPublishedNotifier _notifier = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new InMemoryNotificationRepository();
        var record = new RecordNotificationHandler(_repository, _repository, new FixedTimeProvider(Now));
        _notifier = new ReviewPublishedNotifier(record);
    }

    [Test]
    public async Task HandleAsync_ReviewPublished_OnlyAuthorGetsNotification()
    {
        var author = Guid.NewGuid();
        var submissionId = Guid.NewGuid();
        var e = new ReviewPublishedEvent(Guid.NewGuid(), submissionId, author, "Domaći zadatak 2");

        var created = await _notifier.HandleAsync(e);

        var forAuthor = await _repository.ListForRecipientAsync(author);
        Assert.Multiple(() =>
        {
            Assert.That(created, Is.EqualTo(1));
            Assert.That(forAuthor, Has.Count.EqualTo(1));
            Assert.That(forAuthor[0].EventType, Is.EqualTo(NotificationEventType.ReviewPublished));
            Assert.That(forAuthor[0].Source, Is.EqualTo(new SourceReference(SourceType.Submission, submissionId)));
            Assert.That(forAuthor[0].CreatedAt, Is.EqualTo(Now));
        });
    }

    [Test]
    public async Task HandleAsync_SummaryHasOnlyAssignmentTitle()
    {
        var author = Guid.NewGuid();
        var e = new ReviewPublishedEvent(Guid.NewGuid(), Guid.NewGuid(), author, "Domaći zadatak 2");

        await _notifier.HandleAsync(e);

        var summary = (await _repository.ListForRecipientAsync(author))[0].Summary;
        Assert.That(summary, Is.EqualTo("Dostupan je pregled rada: Domaći zadatak 2"));
    }

    [Test]
    public async Task HandleAsync_SameReviewTwice_NoSecondNotification()
    {
        var author = Guid.NewGuid();
        var e = new ReviewPublishedEvent(Guid.NewGuid(), Guid.NewGuid(), author, "Domaći zadatak 2");

        await _notifier.HandleAsync(e);
        var secondTime = await _notifier.HandleAsync(e);

        var forAuthor = await _repository.ListForRecipientAsync(author);
        Assert.Multiple(() =>
        {
            Assert.That(secondTime, Is.EqualTo(0));
            Assert.That(forAuthor, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task HandleAsync_InvalidData_RecordsNothingAndDoesNotThrow()
    {
        var e = new ReviewPublishedEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, "Domaći zadatak 2");

        var created = await _notifier.HandleAsync(e);

        Assert.That(created, Is.EqualTo(0));
    }
}

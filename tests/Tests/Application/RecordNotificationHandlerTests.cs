using Application.Notifications;
using Domain.Notifications;
using Infrastructure.Notifications;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class RecordNotificationHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);

    /// <summary>Lažni sat koji uvek vraća isto vreme.</summary>
    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;
        public FixedTimeProvider(DateTimeOffset now) => _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
    }

    private static RecordNotificationCommand Command(params Guid[] recipients) =>
        new(
            recipients,
            NotificationEventType.ContentPublished,
            new SourceReference(SourceType.Material, Guid.NewGuid()),
            "Objavljen novi materijal: Predavanje 5",
            "content-published:material-5");

    private static RecordNotificationHandler Handler(InMemoryNotificationRepository repository) =>
        new(repository, new FixedTimeProvider(Now));

    [Test]
    public async Task HandleAsync_NewContent_EveryRecipientGetsOneNotification()
    {
        var repository = new InMemoryNotificationRepository();
        var ana = Guid.NewGuid();
        var marko = Guid.NewGuid();

        var created = await Handler(repository).HandleAsync(Command(ana, marko));

        var forAna = await repository.ListForRecipientAsync(ana);
        Assert.Multiple(() =>
        {
            Assert.That(created, Is.EqualTo(2));
            Assert.That(forAna, Has.Count.EqualTo(1));
            Assert.That(forAna[0].EventType, Is.EqualTo(NotificationEventType.ContentPublished));
            Assert.That(forAna[0].CreatedAt, Is.EqualTo(Now));
            Assert.That(forAna[0].IsRead, Is.False);
        });
    }

    [Test]
    public async Task HandleAsync_SameEventTwice_NoDuplicate()
    {
        var repository = new InMemoryNotificationRepository();
        var ana = Guid.NewGuid();
        var handler = Handler(repository);

        await handler.HandleAsync(Command(ana));
        var secondTime = await handler.HandleAsync(Command(ana));
        var forAna = await repository.ListForRecipientAsync(ana);

        Assert.Multiple(() =>
        {
            Assert.That(secondTime, Is.EqualTo(0));
            Assert.That(forAna, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task HandleAsync_SameRecipientListedTwice_GetsOnlyOne()
    {
        var repository = new InMemoryNotificationRepository();
        var ana = Guid.NewGuid();

        var created = await Handler(repository).HandleAsync(Command(ana, ana));

        Assert.That(created, Is.EqualTo(1));
    }

    [Test]
    public async Task HandleAsync_NoRecipients_RecordsNothingWithoutException()
    {
        var repository = new InMemoryNotificationRepository();

        var created = await Handler(repository).HandleAsync(Command());

        Assert.That(created, Is.EqualTo(0));
    }

    [Test]
    public async Task HandleAsync_EmptyRecipientId_IsSkipped()
    {
        var repository = new InMemoryNotificationRepository();
        var ana = Guid.NewGuid();

        var created = await Handler(repository).HandleAsync(Command(ana, Guid.Empty));

        Assert.That(created, Is.EqualTo(1));
    }

    [Test]
    public async Task HandleAsync_BlankSummary_RecordsNothingWithoutException()
    {
        var repository = new InMemoryNotificationRepository();
        var ana = Guid.NewGuid();
        var command = Command(ana) with { Summary = "   " };

        var created = await Handler(repository).HandleAsync(command);

        var forAna = await repository.ListForRecipientAsync(ana);
        Assert.Multiple(() =>
        {
            Assert.That(created, Is.EqualTo(0));
            Assert.That(forAna, Is.Empty);
        });
    }
}

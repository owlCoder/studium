using Domain.Notifications;
using Infrastructure.Notifications;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// ST-017, US-02 (zahtev 4.1): obaveštenja, status "pročitano" i jedinstvenost događaja
/// ostaju i posle ponovnog pokretanja; oštećen fajl se prijavljuje i ne prepisuje.
/// "Restart" = novo skladište nad istim fajlom.
/// </summary>
[TestFixture]
public sealed class JsonNotificationRepositoryTests
{
    private string _file = string.Empty;

    [SetUp]
    public void SetUp() =>
        _file = Path.Combine(Path.GetTempPath(), $"obavestenja-{Guid.NewGuid():N}.json");

    [TearDown]
    public void TearDown()
    {
        File.Delete(_file);
        File.Delete(_file + ".tmp");
    }

    private static Notification NewNotification(Guid recipientId, string eventKey) =>
        Notification.Create(
            Guid.NewGuid(),
            recipientId,
            NotificationEventType.ContentPublished,
            new SourceReference(SourceType.Material, Guid.NewGuid()),
            "Objavljen je novi materijal.",
            eventKey,
            new DateTimeOffset(2026, 12, 29, 10, 0, 0, TimeSpan.FromHours(1))).Value!;

    [Test]
    public async Task Restart_KeepsNotification()
    {
        // Arrange
        var recipient = Guid.NewGuid();
        var notification = NewNotification(recipient, "content-published:1");
        await new JsonNotificationRepository(_file).AddAsync(notification);

        // Act: "restart"
        var afterRestart = new JsonNotificationRepository(_file);
        var list = await afterRestart.ListForRecipientAsync(recipient);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(list.Select(n => n.Id), Is.EqualTo(new[] { notification.Id }));
            Assert.That(list.Single().Summary, Is.EqualTo("Objavljen je novi materijal."));
        });
    }

    [Test]
    public async Task Restart_KeepsReadStatus()
    {
        // Arrange
        var notification = NewNotification(Guid.NewGuid(), "content-published:1");
        var before = new JsonNotificationRepository(_file);
        await before.AddAsync(notification);
        var stored = await before.GetByIdAsync(notification.Id);
        stored!.MarkAsRead();
        await before.SaveAsync(stored);

        // Act: "restart"
        var again = await new JsonNotificationRepository(_file).GetByIdAsync(notification.Id);

        // Assert
        Assert.That(again!.IsRead, Is.True);
    }

    [Test]
    public async Task Restart_SameEvent_IsNotDuplicated()
    {
        // Arrange
        var recipient = Guid.NewGuid();
        await new JsonNotificationRepository(_file).AddAsync(NewNotification(recipient, "content-published:1"));

        // Act: posle restarta isti događaj stiže ponovo
        var afterRestart = new JsonNotificationRepository(_file);
        var added = await afterRestart.AddAsync(NewNotification(recipient, "content-published:1"));
        var list = await afterRestart.ListForRecipientAsync(recipient);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(added, Is.False);
            Assert.That(list, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task MissingFile_EmptyList_StoreWorks()
    {
        // Arrange: fajl još ne postoji (prvo pokretanje)
        var repository = new JsonNotificationRepository(_file);

        // Act
        var list = await repository.ListForRecipientAsync(Guid.NewGuid());
        var status = await repository.CheckAsync();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(list, Is.Empty);
            Assert.That(status.IsSuccess, Is.True);
            Assert.That(File.Exists(_file), Is.False);
        });
    }

    [Test]
    public async Task CorruptFile_ReportsError_AndIsNotOverwritten()
    {
        // Arrange
        File.WriteAllText(_file, "{ ovo nije json");
        var repository = new JsonNotificationRepository(_file);

        // Act
        var status = await repository.CheckAsync();
        var added = await repository.AddAsync(NewNotification(Guid.NewGuid(), "content-published:1"));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(status.IsSuccess, Is.False);
            Assert.That(status.Error, Is.Not.Empty);
            Assert.That(added, Is.False);
            Assert.That(File.ReadAllText(_file), Is.EqualTo("{ ovo nije json"));
        });
    }

    [Test]
    public async Task UnknownFileVersion_IsReportedAsError()
    {
        // Arrange
        File.WriteAllText(_file, "{\"version\": 99, \"notifications\": []}");
        var repository = new JsonNotificationRepository(_file);

        // Act
        var status = await repository.CheckAsync();

        // Assert
        Assert.That(status.IsSuccess, Is.False);
    }
}

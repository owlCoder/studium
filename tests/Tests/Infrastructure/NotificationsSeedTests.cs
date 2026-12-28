using Domain.Notifications;
using Infrastructure.Demo;
using Infrastructure.Notifications;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// ST-017, zahtev 4.1: seed upisuje demo obaveštenja samo kada fajla nema
/// i nikad ne prepisuje postojeće podatke.
/// </summary>
[TestFixture]
public sealed class NotificationsSeedTests
{
    private string _file = string.Empty;

    [SetUp]
    public void SetUp() =>
        _file = Path.Combine(Path.GetTempPath(), $"seed-{Guid.NewGuid():N}.json");

    [TearDown]
    public void TearDown() => File.Delete(_file);

    [Test]
    public void DemoNotifications_AreValidAndUnique()
    {
        var demo = DemoNotifications.Create();

        Assert.Multiple(() =>
        {
            Assert.That(demo, Has.Count.EqualTo(3));
            Assert.That(demo.Select(n => n.EventKey).Distinct().Count(), Is.EqualTo(3));
            Assert.That(demo.Count(n => n.IsRead), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task EnsureCreated_NoFile_WritesDemoNotifications()
    {
        // Act
        var seeded = NotificationsJsonFile.EnsureCreated(_file, DemoNotifications.Create());
        var repository = new JsonNotificationRepository(_file);
        var list = await repository.ListForRecipientAsync(DemoData.DemoStudentId);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(seeded.IsSuccess, Is.True);
            Assert.That(list, Has.Count.EqualTo(3));
        });
    }

    [Test]
    public async Task EnsureCreated_ExistingFile_IsNotOverwritten()
    {
        // Arrange: u fajlu već postoji jedno korisnikovo obaveštenje
        var mine = Notification.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            NotificationEventType.ContentPublished,
            new SourceReference(SourceType.Material, Guid.NewGuid()),
            "Moje obaveštenje",
            "content-published:moje",
            new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero)).Value!;
        var repository = new JsonNotificationRepository(_file);
        await repository.AddAsync(mine);
        var before = File.ReadAllText(_file);

        // Act
        var seeded = NotificationsJsonFile.EnsureCreated(_file, DemoNotifications.Create());

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(seeded.IsSuccess, Is.True);
            Assert.That(File.ReadAllText(_file), Is.EqualTo(before));
        });
    }

    [Test]
    public void EnsureCreated_CorruptFile_IsNotOverwritten()
    {
        // Arrange
        File.WriteAllText(_file, "{ ovo nije json");

        // Act
        var seeded = NotificationsJsonFile.EnsureCreated(_file, DemoNotifications.Create());

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(seeded.IsSuccess, Is.True);
            Assert.That(File.ReadAllText(_file), Is.EqualTo("{ ovo nije json"));
        });
    }
}

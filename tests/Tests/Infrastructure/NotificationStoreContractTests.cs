using Application.Notifications;
using Domain.Notifications;
using Infrastructure.Notifications;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// ST-017, US-02: isti ugovor skladišta obaveštenja važi i za memorijsko i za JSON skladište.
/// Isti testovi se pokreću nad obe implementacije (Liskov: implementacije su zamenljive).
/// </summary>
public abstract class NotificationStoreContractTests
{
    /// <summary>Svaka izvedena klasa daje svoje skladište; testovi ne znaju koje je.</summary>
    protected abstract (INotificationReader Reader, INotificationWriter Writer) CreateStore();

    protected static Notification NewNotification(Guid recipientId, string eventKey) =>
        Notification.Create(
            Guid.NewGuid(),
            recipientId,
            NotificationEventType.ContentPublished,
            new SourceReference(SourceType.Material, Guid.NewGuid()),
            "Objavljen je novi materijal.",
            eventKey,
            new DateTimeOffset(2026, 12, 29, 10, 0, 0, TimeSpan.FromHours(1))).Value!;

    [Test]
    public async Task Add_ThenList_ReturnsNotificationForRecipient()
    {
        // Arrange
        var (reader, writer) = CreateStore();
        var recipient = Guid.NewGuid();
        var notification = NewNotification(recipient, "content-published:1");

        // Act
        var added = await writer.AddAsync(notification);
        var list = await reader.ListForRecipientAsync(recipient);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(added, Is.True);
            Assert.That(list.Select(n => n.Id), Is.EqualTo(new[] { notification.Id }));
        });
    }

    [Test]
    public async Task Add_SameEventTwice_SecondIsRejected()
    {
        // Arrange
        var (reader, writer) = CreateStore();
        var recipient = Guid.NewGuid();

        // Act
        var first = await writer.AddAsync(NewNotification(recipient, "content-published:1"));
        var second = await writer.AddAsync(NewNotification(recipient, "content-published:1"));
        var list = await reader.ListForRecipientAsync(recipient);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(first, Is.True);
            Assert.That(second, Is.False);
            Assert.That(list, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task List_ShowsOnlyOwnNotifications()
    {
        // Arrange
        var (reader, writer) = CreateStore();
        var me = Guid.NewGuid();
        var someoneElse = Guid.NewGuid();
        await writer.AddAsync(NewNotification(me, "content-published:1"));
        await writer.AddAsync(NewNotification(someoneElse, "content-published:1"));

        // Act
        var list = await reader.ListForRecipientAsync(me);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(list, Has.Count.EqualTo(1));
            Assert.That(list.Single().RecipientId, Is.EqualTo(me));
        });
    }

    [Test]
    public async Task Save_MarkedAsRead_StaysRead()
    {
        // Arrange
        var (reader, writer) = CreateStore();
        var notification = NewNotification(Guid.NewGuid(), "content-published:1");
        await writer.AddAsync(notification);
        var stored = await reader.GetByIdAsync(notification.Id);
        stored!.MarkAsRead();

        // Act
        var saved = await writer.SaveAsync(stored);
        var again = await reader.GetByIdAsync(notification.Id);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.True);
            Assert.That(again!.IsRead, Is.True);
        });
    }

    [Test]
    public async Task Save_UnknownNotification_ReturnsFalse()
    {
        // Arrange
        var (_, writer) = CreateStore();

        // Act
        var saved = await writer.SaveAsync(NewNotification(Guid.NewGuid(), "content-published:1"));

        // Assert
        Assert.That(saved, Is.False);
    }
}

/// <summary>Ugovor nad memorijskim skladištem.</summary>
[TestFixture]
public sealed class InMemoryNotificationStoreContractTests : NotificationStoreContractTests
{
    protected override (INotificationReader Reader, INotificationWriter Writer) CreateStore()
    {
        var store = new InMemoryNotificationRepository();
        return (store, store);
    }
}

/// <summary>Ugovor nad JSON skladištem; svaki test ima svoj privremeni fajl.</summary>
[TestFixture]
public sealed class JsonNotificationStoreContractTests : NotificationStoreContractTests
{
    private string _file = string.Empty;

    [SetUp]
    public void SetUp() =>
        _file = Path.Combine(Path.GetTempPath(), $"ugovor-{Guid.NewGuid():N}.json");

    [TearDown]
    public void TearDown() => File.Delete(_file);

    protected override (INotificationReader Reader, INotificationWriter Writer) CreateStore()
    {
        var store = new JsonNotificationRepository(_file);
        return (store, store);
    }
}

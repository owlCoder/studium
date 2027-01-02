using NUnit.Framework;
using Domain.Common;
using Domain.Notifications;

namespace Tests.Domain;

[TestFixture]
public sealed class NotificationTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 11, 10, 12, 0, 0, TimeSpan.FromHours(1));

    private static SourceReference AnySource() =>
        new(SourceType.Assignment, Guid.NewGuid());

    private static Result<Notification> Create(
        Guid? recipientId = null,
        NotificationEventType eventType = NotificationEventType.ReviewPublished,
        SourceReference? source = null,
        string summary = "Objavljen pregled rada: Zadatak 1",
        string eventKey = "review-published:42") =>
        Notification.Create(
            Guid.NewGuid(),
            recipientId ?? Guid.NewGuid(),
            eventType,
            source ?? AnySource(),
            summary,
            eventKey,
            CreatedAt);

    private static void AssertFails(Result<Notification> result, string error)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Value, Is.Null);
            Assert.That(result.Error, Is.EqualTo(error));
        });
    }

    [Test]
    public void Create_ValidData_SucceedsAndIsUnread()
    {
        var result = Create();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value!.IsRead, Is.False);
        });
    }

    [Test]
    public void Create_TrimsSummaryAndEventKey()
    {
        var notification = Create(summary: "  Promenjen rok  ", eventKey: " deadline-changed:7 ").Value!;

        Assert.Multiple(() =>
        {
            Assert.That(notification.Summary, Is.EqualTo("Promenjen rok"));
            Assert.That(notification.EventKey, Is.EqualTo("deadline-changed:7"));
            Assert.That(notification.CreatedAt, Is.EqualTo(CreatedAt));
        });
    }

    [TestCase(NotificationEventType.ContentPublished)]
    [TestCase(NotificationEventType.DeadlineChanged)]
    [TestCase(NotificationEventType.ReviewPublished)]
    public void Create_AcceptsEachDefinedEventType(NotificationEventType eventType)
    {
        var result = Create(eventType: eventType);

        Assert.That(result.Value!.EventType, Is.EqualTo(eventType));
    }

    [Test]
    public void Create_UndefinedEventType_Fails()
    {
        AssertFails(Create(eventType: (NotificationEventType)99), "Nepoznata vrsta događaja.");
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Create_BlankSummary_Fails(string summary)
    {
        AssertFails(Create(summary: summary), "Kratak opis obaveštenja je obavezan.");
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Create_BlankEventKey_Fails(string eventKey)
    {
        AssertFails(Create(eventKey: eventKey), "Ključ poslovnog događaja je obavezan.");
    }

    [Test]
    public void Create_EmptyRecipient_Fails()
    {
        AssertFails(Create(recipientId: Guid.Empty), "Primalac obaveštenja mora biti zadat.");
    }

    [Test]
    public void Create_MissingSource_Fails()
    {
        var result = Notification.Create(
            Guid.NewGuid(), Guid.NewGuid(), NotificationEventType.ReviewPublished, null, "Opis", "kljuc:1", CreatedAt);

        AssertFails(result, "Izvor obaveštenja mora biti zadat.");
    }

    [Test]
    public void Create_SourceWithEmptyId_Fails()
    {
        AssertFails(
            Create(source: new SourceReference(SourceType.Material, Guid.Empty)),
            "Identifikator izvora mora biti zadat.");
    }

    [Test]
    public void Create_SourceWithUndefinedType_Fails()
    {
        AssertFails(
            Create(source: new SourceReference((SourceType)99, Guid.NewGuid())),
            "Nepoznata vrsta izvora.");
    }

    [Test]
    public void SourceReference_EqualByValue()
    {
        var id = Guid.NewGuid();

        Assert.That(new SourceReference(SourceType.Material, id), Is.EqualTo(new SourceReference(SourceType.Material, id)));
    }
}

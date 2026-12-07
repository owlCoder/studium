using Application.Notifications;
using Domain.Enrollments;
using Domain.Notifications;
using Infrastructure.Notifications;
using Infrastructure.Repositories;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// US-02: promena roka pravi jedno obaveštenje po upisanom studentu;
/// dve različite promene prave dva, a ponovljena obrada iste promene ne pravi novo.
/// </summary>
[TestFixture]
public sealed class DeadlineChangedNotifierTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid AssignmentId = Guid.NewGuid();

    /// <summary>Lažni sat koji uvek vraća isto vreme.</summary>
    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;
        public FixedTimeProvider(DateTimeOffset now) => _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
    }

    private static Enrollment Enroll(Guid studentId, bool active = true)
    {
        var enrollment = Enrollment.Create(Guid.NewGuid(), studentId, OfferingId, DateTimeOffset.UtcNow).Value!;
        if (!active)
            enrollment.End();
        return enrollment;
    }

    private static (DeadlineChangedNotifier Notifier, InMemoryNotificationRepository Notifications)
        Create(params Enrollment[] enrollments)
    {
        var recipients = new EnrollmentNotificationRecipientReader(new EnrollmentRepository(enrollments));
        var notifications = new InMemoryNotificationRepository();
        var record = new RecordNotificationHandler(notifications, new FixedTimeProvider(Now));
        return (new DeadlineChangedNotifier(recipients, record), notifications);
    }

    /// <summary>Novi rok 10.12.2026. 23:59 po beogradskom vremenu (UTC+1).</summary>
    private static DeadlineChangedEvent Change(DateTimeOffset? deadline = null) => new(
        AssignmentId,
        OfferingId,
        "Projektni zadatak",
        deadline ?? new DateTimeOffset(2026, 12, 10, 23, 59, 0, TimeSpan.FromHours(1)));

    [Test]
    public async Task HandleAsync_EveryEnrolledStudentGetsOneNotification()
    {
        var ana = Guid.NewGuid();
        var marko = Guid.NewGuid();
        var (notifier, notifications) = Create(Enroll(ana), Enroll(marko));

        var created = await notifier.HandleAsync(Change());

        var forAna = await notifications.ListForRecipientAsync(ana);
        Assert.Multiple(() =>
        {
            Assert.That(created, Is.EqualTo(2));
            Assert.That(forAna, Has.Count.EqualTo(1));
            Assert.That(forAna[0].EventType, Is.EqualTo(NotificationEventType.DeadlineChanged));
            Assert.That(forAna[0].Source, Is.EqualTo(new SourceReference(SourceType.Assignment, AssignmentId)));
        });
    }

    [Test]
    public async Task HandleAsync_SummaryHasTitleAndNewDeadline()
    {
        var ana = Guid.NewGuid();
        var (notifier, notifications) = Create(Enroll(ana));

        await notifier.HandleAsync(Change());

        var forAna = await notifications.ListForRecipientAsync(ana);
        Assert.That(forAna[0].Summary,
            Is.EqualTo("Promenjen je rok zadatka Projektni zadatak: novi rok je 10.12.2026. 23:59"));
    }

    [Test]
    public async Task HandleAsync_TwoDifferentChanges_MakeTwoNotifications()
    {
        var ana = Guid.NewGuid();
        var (notifier, notifications) = Create(Enroll(ana));

        await notifier.HandleAsync(Change());
        await notifier.HandleAsync(Change(new DateTimeOffset(2026, 12, 12, 23, 59, 0, TimeSpan.FromHours(1))));

        var forAna = await notifications.ListForRecipientAsync(ana);
        Assert.That(forAna, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task HandleAsync_SameChangeProcessedTwice_MakesOneNotification()
    {
        var ana = Guid.NewGuid();
        var (notifier, notifications) = Create(Enroll(ana));

        var first = await notifier.HandleAsync(Change());
        var second = await notifier.HandleAsync(Change());

        var forAna = await notifications.ListForRecipientAsync(ana);
        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(1));
            Assert.That(second, Is.EqualTo(0));
            Assert.That(forAna, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task HandleAsync_StudentWithoutActiveEnrollment_IsNotNotified()
    {
        var enrolled = Guid.NewGuid();
        var left = Guid.NewGuid();
        var (notifier, notifications) = Create(Enroll(enrolled), Enroll(left, active: false));

        var created = await notifier.HandleAsync(Change());

        var forLeft = await notifications.ListForRecipientAsync(left);
        Assert.Multiple(() =>
        {
            Assert.That(created, Is.EqualTo(1));
            Assert.That(forLeft, Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_InvalidEvent_ReturnsZeroWithoutException()
    {
        var (notifier, _) = Create(Enroll(Guid.NewGuid()));

        var missing = await notifier.HandleAsync(null);
        var noAssignment = await notifier.HandleAsync(Change() with { AssignmentId = Guid.Empty });

        Assert.Multiple(() =>
        {
            Assert.That(missing, Is.EqualTo(0));
            Assert.That(noAssignment, Is.EqualTo(0));
        });
    }

    [Test]
    public void EventKey_ContainsAssignmentAndNewDeadline()
    {
        var key = DeadlineChangedNotifier.EventKey(Change());

        Assert.That(key, Is.EqualTo($"deadline-changed:{AssignmentId}:20261210T225900Z"));
    }
}

using Application.Assignments;
using Application.Notifications;
using Domain.Assignments;
using Domain.Entities;
using Domain.Notifications;
using Infrastructure.Notifications;
using Infrastructure.Repositories;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class AssignmentPublishedNotifierTests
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

    private static readonly Guid OfferingId = Guid.NewGuid();

    private static Assignment CreateAssignment(bool publish)
    {
        var assignment = Assignment.CreateDraft(
            Guid.NewGuid(),
            OfferingId,
            "Projektni zadatak",
            "Opis zadatka",
            "Uputstvo za izradu",
            Now.AddDays(7)).Value!;
        if (publish)
            assignment.Publish();
        return assignment;
    }

    private static Enrollment Enroll(Guid studentId, bool active = true)
    {
        var enrollment = new Enrollment { OfferingId = OfferingId, StudentId = studentId };
        if (!active)
            enrollment.Terminate();
        return enrollment;
    }

    private static (AssignmentPublishedNotifier Notifier, InMemoryNotificationRepository Notifications)
        Create(Assignment assignment, params Enrollment[] enrollments)
    {
        var assignments = new Mock<IAssignmentRepository>();
        assignments
            .Setup(x => x.FindAsync(assignment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(assignment);

        var recipients = new EnrollmentNotificationRecipientReader(new EnrollmentRepository(enrollments));
        var notifications = new InMemoryNotificationRepository();
        var record = new RecordNotificationHandler(notifications, new FixedTimeProvider(Now));

        return (new AssignmentPublishedNotifier(assignments.Object, recipients, record), notifications);
    }

    [Test]
    public async Task HandleAsync_PublishedAssignment_EveryEnrolledStudentIsNotified()
    {
        var ana = Guid.NewGuid();
        var marko = Guid.NewGuid();
        var assignment = CreateAssignment(publish: true);
        var (notifier, notifications) = Create(assignment, Enroll(ana), Enroll(marko));

        var created = await notifier.HandleAsync(assignment.Id);

        var forAna = await notifications.ListForRecipientAsync(ana);
        Assert.Multiple(() =>
        {
            Assert.That(created, Is.EqualTo(2));
            Assert.That(forAna, Has.Count.EqualTo(1));
            Assert.That(forAna[0].Summary, Is.EqualTo("Objavljen je novi zadatak: Projektni zadatak"));
            Assert.That(forAna[0].Source, Is.EqualTo(new SourceReference(SourceType.Assignment, assignment.Id)));
        });
    }

    [Test]
    public async Task HandleAsync_StudentWithoutActiveEnrollment_IsNotNotified()
    {
        var enrolled = Guid.NewGuid();
        var left = Guid.NewGuid();
        var assignment = CreateAssignment(publish: true);
        var (notifier, notifications) = Create(assignment, Enroll(enrolled), Enroll(left, active: false));

        var created = await notifier.HandleAsync(assignment.Id);

        var forLeft = await notifications.ListForRecipientAsync(left);
        Assert.Multiple(() =>
        {
            Assert.That(created, Is.EqualTo(1));
            Assert.That(forLeft, Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_DraftAssignment_NoNotification()
    {
        var ana = Guid.NewGuid();
        var draft = CreateAssignment(publish: false);
        var (notifier, notifications) = Create(draft, Enroll(ana));

        var created = await notifier.HandleAsync(draft.Id);

        var forAna = await notifications.ListForRecipientAsync(ana);
        Assert.Multiple(() =>
        {
            Assert.That(created, Is.EqualTo(0));
            Assert.That(forAna, Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_UnknownAssignment_ReturnsZeroWithoutException()
    {
        var assignment = CreateAssignment(publish: true);
        var (notifier, _) = Create(assignment);

        var created = await notifier.HandleAsync(Guid.NewGuid());

        Assert.That(created, Is.EqualTo(0));
    }

    [Test]
    public async Task AssignmentPublishedAsync_AsListener_NotifiesEnrolledStudents()
    {
        // Arrange
        var ana = Guid.NewGuid();
        var assignment = CreateAssignment(publish: true);
        var (notifier, notifications) = Create(assignment, Enroll(ana));
        IAssignmentPublishedListener listener = notifier;

        // Act
        await listener.AssignmentPublishedAsync(assignment.Id);

        // Assert
        var mine = await notifications.ListForRecipientAsync(ana);
        Assert.That(mine, Has.Count.EqualTo(1));
    }
}

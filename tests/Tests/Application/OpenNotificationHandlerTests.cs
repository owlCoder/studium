using Application.Access;
using Application.Notifications;
using Domain.Notifications;
using Infrastructure.Notifications;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class OpenNotificationHandlerTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();

    /// <summary>Lažna pravila: korisnik vidi objavljen sadržaj samo na izvođenjima gde je upisan.</summary>
    private sealed class EnrollmentPolicy : IContentAccessPolicy
    {
        public HashSet<Guid> ActiveEnrollments { get; } = new();

        public Task<bool> CanViewAsync(
            UserContext user, Guid offeringId, ContentState state, CancellationToken cancellationToken = default) =>
            Task.FromResult(state == ContentState.Published && ActiveEnrollments.Contains(offeringId));
    }

    /// <summary>Skladište koje ne uspeva da sačuva izmenu (obaveštenje je u međuvremenu nestalo).</summary>
    private sealed class FailingSaveWriter : INotificationWriter
    {
        public Task<bool> AddAsync(Notification notification, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<bool> SaveAsync(Notification notification, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
    }

    private InMemoryNotificationRepository _notifications = null!;
    private InMemorySourceStateReader _sources = null!;
    private EnrollmentPolicy _policy = null!;
    private OpenNotificationHandler _handler = null!;
    private UserContext _student = null!;
    private SourceReference _material = null!;

    [SetUp]
    public void SetUp()
    {
        _notifications = new InMemoryNotificationRepository();
        _sources = new InMemorySourceStateReader();
        _policy = new EnrollmentPolicy();
        _handler = new OpenNotificationHandler(_notifications, _notifications, _sources, _policy);
        _student = new UserContext(Guid.NewGuid(), UserRole.Student);
        _material = new SourceReference(SourceType.Material, Guid.NewGuid());

        _policy.ActiveEnrollments.Add(OfferingId);
        _sources.Set(_material, new SourceState(OfferingId, ContentState.Published));
    }

    private async Task<Notification> AddNotificationFor(Guid recipientId)
    {
        var notification = Notification.Create(
            Guid.NewGuid(),
            recipientId,
            NotificationEventType.ContentPublished,
            _material,
            "Objavljen je novi materijal: Predavanje 5",
            $"content-published:{_material.Id}",
            new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero)).Value!;
        await _notifications.AddAsync(notification);
        return notification;
    }

    [Test]
    public async Task HandleAsync_AvailableSource_ReturnsSourceAndMarksRead()
    {
        var notification = await AddNotificationFor(_student.UserId);

        var result = await _handler.HandleAsync(notification.Id, _student);

        var stored = await _notifications.GetByIdAsync(notification.Id);
        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(OpenNotificationOutcome.Opened));
            Assert.That(result.Source, Is.EqualTo(_material));
            Assert.That(stored!.IsRead, Is.True);
        });
    }

    [Test]
    public async Task HandleAsync_WithdrawnSource_ReturnsReasonWithoutSource()
    {
        var notification = await AddNotificationFor(_student.UserId);
        _sources.Set(_material, new SourceState(OfferingId, ContentState.Withdrawn));

        var result = await _handler.HandleAsync(notification.Id, _student);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(OpenNotificationOutcome.Withdrawn));
            Assert.That(result.Message, Is.EqualTo("Sadržaj je povučen."));
            Assert.That(result.Source, Is.Null);
        });
    }

    [Test]
    public async Task HandleAsync_SomeoneElsesNotification_LooksLikeMissing()
    {
        var notification = await AddNotificationFor(Guid.NewGuid());

        var foreign = await _handler.HandleAsync(notification.Id, _student);
        var missing = await _handler.HandleAsync(Guid.NewGuid(), _student);

        var stored = await _notifications.GetByIdAsync(notification.Id);
        Assert.Multiple(() =>
        {
            Assert.That(foreign.Outcome, Is.EqualTo(OpenNotificationOutcome.NotFound));
            Assert.That(foreign.Message, Is.EqualTo(missing.Message));
            Assert.That(stored!.IsRead, Is.False);
        });
    }

    [Test]
    public async Task HandleAsync_SaveFails_ReturnsNotFoundWithoutSource()
    {
        var notification = await AddNotificationFor(_student.UserId);
        var handler = new OpenNotificationHandler(_notifications, new FailingSaveWriter(), _sources, _policy);

        var result = await handler.HandleAsync(notification.Id, _student);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(OpenNotificationOutcome.NotFound));
            Assert.That(result.Source, Is.Null);
        });
    }
}

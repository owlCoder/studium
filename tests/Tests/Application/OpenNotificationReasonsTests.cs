using Application.Access;
using Application.Notifications;
using Domain.Notifications;
using Infrastructure.Notifications;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// US-08: kada sadržaj iz obaveštenja nije dostupan, korisnik dobija jasan razlog,
/// a nikad sam sadržaj ni vezu ka njemu.
/// </summary>
[TestFixture]
public sealed class OpenNotificationReasonsTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();

    /// <summary>Lažna pravila: objavljen sadržaj vidi samo ko je upisan na izvođenje.</summary>
    private sealed class EnrollmentPolicy : IContentAccessPolicy
    {
        public HashSet<Guid> ActiveEnrollments { get; } = new();

        public Task<bool> CanViewAsync(
            UserContext user, Guid offeringId, ContentState state, CancellationToken cancellationToken = default) =>
            Task.FromResult(state == ContentState.Published && ActiveEnrollments.Contains(offeringId));
    }

    private InMemoryNotificationRepository _notifications = null!;
    private InMemorySourceStateReader _sources = null!;
    private EnrollmentPolicy _policy = null!;
    private OpenNotificationHandler _handler = null!;
    private UserContext _student = null!;
    private SourceReference _assignment = null!;

    [SetUp]
    public void SetUp()
    {
        _notifications = new InMemoryNotificationRepository();
        _sources = new InMemorySourceStateReader();
        _policy = new EnrollmentPolicy();
        _handler = new OpenNotificationHandler(_notifications, _notifications, _sources, _policy);
        _student = new UserContext(Guid.NewGuid(), UserRole.Student);
        _assignment = new SourceReference(SourceType.Assignment, Guid.NewGuid());

        _policy.ActiveEnrollments.Add(OfferingId);
        _sources.Set(_assignment, new SourceState(OfferingId, ContentState.Published));
    }

    private async Task<Notification> AddNotificationFor(Guid recipientId)
    {
        var notification = Notification.Create(
            Guid.NewGuid(),
            recipientId,
            NotificationEventType.ContentPublished,
            _assignment,
            "Objavljen je novi zadatak: Projekat",
            $"assignment-published:{_assignment.Id}",
            new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero)).Value!;
        await _notifications.AddAsync(notification);
        return notification;
    }

    [Test]
    public async Task EnrollmentEnded_SaysNoAccessAndHidesSource()
    {
        var notification = await AddNotificationFor(_student.UserId);
        _policy.ActiveEnrollments.Remove(OfferingId);

        var result = await _handler.HandleAsync(notification.Id, _student);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(OpenNotificationOutcome.NoAccess));
            Assert.That(result.Message, Is.EqualTo("Više nemate pristup ovom predmetu."));
            Assert.That(result.Source, Is.Null);
        });
    }

    [Test]
    public async Task SourceNoLongerExists_SaysWithdrawn()
    {
        var notification = await AddNotificationFor(_student.UserId);
        var emptySources = new InMemorySourceStateReader();
        var handler = new OpenNotificationHandler(_notifications, _notifications, emptySources, _policy);

        var result = await handler.HandleAsync(notification.Id, _student);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(OpenNotificationOutcome.Withdrawn));
            Assert.That(result.Message, Is.EqualTo("Sadržaj je povučen."));
        });
    }

    [Test]
    public async Task MissingNotification_SaysNotFound()
    {
        var result = await _handler.HandleAsync(Guid.NewGuid(), _student);

        Assert.Multiple(() =>
        {
            Assert.That(result.Outcome, Is.EqualTo(OpenNotificationOutcome.NotFound));
            Assert.That(result.Message, Is.EqualTo("Obaveštenje nije pronađeno."));
        });
    }

    [Test]
    public async Task MissingUser_SaysNotFoundWithoutException()
    {
        var notification = await AddNotificationFor(_student.UserId);

        var result = await _handler.HandleAsync(notification.Id, null);

        Assert.That(result.Outcome, Is.EqualTo(OpenNotificationOutcome.NotFound));
    }

    [Test]
    public async Task UnavailableSource_StillMarksNotificationAsRead()
    {
        var notification = await AddNotificationFor(_student.UserId);
        _sources.Set(_assignment, new SourceState(OfferingId, ContentState.Withdrawn));

        await _handler.HandleAsync(notification.Id, _student);

        var stored = await _notifications.GetByIdAsync(notification.Id);
        Assert.That(stored!.IsRead, Is.True);
    }
}

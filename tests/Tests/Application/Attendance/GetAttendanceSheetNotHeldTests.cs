using NUnit.Framework;
using Application.Attendance;
using Domain.TeachingSessions;
using Infrastructure.Attendance;
using Infrastructure.TeachingSessions;

namespace Tests.Application.Attendance;

/// <summary>
/// Spisak za prisustvo se nudi samo za održan termin (ST-032).
/// </summary>
[TestFixture]
public sealed class GetAttendanceSheetNotHeldTests
{
    private static readonly DateTime Start = new(2026, 11, 7, 10, 0, 0);

    private static async Task<(GetAttendanceSheetHandler Handler, TeachingSession Session)> SetUpAsync(
        bool cancel)
    {
        var sessions = new InMemorySessionRepository();
        var session = new TeachingSession(
            Guid.NewGuid(), "Vežbe", Guid.NewGuid(), null, Start, Start.AddMinutes(90), "Učionica 101");
        if (cancel)
            session.Cancel();
        await sessions.AddAsync(session);

        var handler = new GetAttendanceSheetHandler(
            sessions,
            new InMemoryEligibilityProvider(),
            new InMemoryAttendanceRepository());
        return (handler, session);
    }

    [Test]
    public async Task PlannedSession_IsRejected()
    {
        var (handler, session) = await SetUpAsync(cancel: false);

        var error = Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.HandleAsync(session.Id));

        Assert.That(error!.Message, Is.EqualTo("Spisak podobnih se nudi samo za održan termin."));
    }

    [Test]
    public async Task CancelledSession_IsRejected()
    {
        var (handler, session) = await SetUpAsync(cancel: true);

        Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(session.Id));
    }
}

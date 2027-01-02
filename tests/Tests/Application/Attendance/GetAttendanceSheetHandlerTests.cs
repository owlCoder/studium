using NUnit.Framework;
using Application.Attendance;
using Domain.Attendance;
using Domain.TeachingSessions;
using Infrastructure.Attendance;
using Infrastructure.TeachingSessions;

namespace Tests.Application.Attendance;

/// <summary>
/// Spisak za prisustvo sačuvanog termina (ST-032).
/// </summary>
[TestFixture]
public sealed class GetAttendanceSheetHandlerTests
{
    private static readonly DateTime Start = new(2026, 11, 7, 10, 0, 0);

    private InMemorySessionRepository _sessions = null!;
    private InMemoryEligibilityProvider _eligibility = null!;
    private InMemoryAttendanceRepository _attendance = null!;
    private GetAttendanceSheetHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _sessions = new InMemorySessionRepository();
        _eligibility = new InMemoryEligibilityProvider();
        _attendance = new InMemoryAttendanceRepository();
        _handler = new GetAttendanceSheetHandler(_sessions, _eligibility, _attendance);
    }

    private async Task<TeachingSession> HeldSessionAsync(Guid offeringId, Guid groupId)
    {
        var session = new TeachingSession(
            Guid.NewGuid(), "Vežbe", offeringId, groupId, Start, Start.AddMinutes(90), "Učionica 101");
        session.MarkHeld();
        await _sessions.AddAsync(session);
        return session;
    }

    [Test]
    public async Task HeldSession_ListsEligibleStudentsWithCurrentState()
    {
        var offering = Guid.NewGuid();
        var v1 = Guid.NewGuid();
        var ana = Guid.NewGuid();
        var marko = Guid.NewGuid();
        _eligibility.Add(offering, v1, ana).Add(offering, v1, marko);
        var session = await HeldSessionAsync(offering, v1);
        var attendance = await _attendance.GetOrCreateAsync(session.Id);
        attendance.Record(ana, AttendanceState.Prisutan, Guid.NewGuid());

        var sheet = await _handler.HandleAsync(session.Id);

        Assert.That(sheet, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(sheet!.SessionId, Is.EqualTo(session.Id));
            Assert.That(sheet.EnteredCount, Is.EqualTo(1));
            Assert.That(sheet.UnrecordedCount, Is.EqualTo(1));
            Assert.That(sheet.Students.Single(s => s.StudentId == marko).State,
                Is.EqualTo(AttendanceState.Neevidentirano));
        });
    }
}

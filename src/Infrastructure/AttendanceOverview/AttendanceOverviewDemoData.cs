using Domain.Attendance;
using Domain.TeachingSessions;
using Infrastructure.Access;
using Infrastructure.Attendance;
using Infrastructure.Demo;

namespace Infrastructure.AttendanceOverview;

/// <summary>
/// Sintetički demo podaci za ST-034 (API i ConsoleUi). Nema stvarnih studentskih podataka.
/// <para>
/// Prati primer iz specifikacije ST-034: demo student ima 10 termina, jedan je otkazan,
/// dva su za grupu V2 u kojoj nije, a od 7 podobnih: 4 Prisutan, 1 Odsutan,
/// 2 Neevidentirano → 80%.
/// </para>
/// </summary>
public static class AttendanceOverviewDemoData
{
    /// <summary>Izvođenje ERS 2026/2027 za demo pregleda prisustva.</summary>
    public static readonly Guid OfferingId = Guid.Parse("03403400-0000-0000-0000-000000000001");

    public static readonly Guid GroupV1 = Guid.Parse("03403400-0000-0000-0000-0000000000a1");
    public static readonly Guid GroupV2 = Guid.Parse("03403400-0000-0000-0000-0000000000a2");

    /// <summary>Demo student (isti kao u ostalim demo scenarijima, zaglavlje X-Demo-UserId).</summary>
    public static readonly Guid StudentId = DemoData.DemoStudentId;

    /// <summary>Drugi student u grupi V1 (da se vidi da pregled ne meša tuđe zapise).</summary>
    public static readonly Guid SecondStudentId = Guid.Parse("03403400-0000-0000-0000-0000000000b2");

    /// <summary>Student iz grupe V2.</summary>
    public static readonly Guid OtherGroupStudentId = Guid.Parse("03403400-0000-0000-0000-0000000000b3");

    /// <summary>Nastavnik angažovan na izvođenju (isti kao demo nastavnik ERS).</summary>
    public static readonly Guid TeacherId = DemoData.ErsTeacherId;

    /// <summary>Skup demo adaptera koji dele iste podatke.</summary>
    public sealed record Stores(
        InMemoryTeachingSessionReader Sessions,
        InMemoryEligibilityProvider Eligibility,
        InMemoryAttendanceRepository Attendance,
        InMemoryMembershipReader Memberships);

    /// <summary>Pravi nove, međusobno povezane memorijske adaptere sa demo podacima.</summary>
    public static Stores Create()
    {
        var memberships = new InMemoryMembershipReader(new[]
        {
            new OfferingMembership(StudentId, OfferingId, MembershipKind.Student, IsActive: true),
            new OfferingMembership(SecondStudentId, OfferingId, MembershipKind.Student, IsActive: true),
            new OfferingMembership(OtherGroupStudentId, OfferingId, MembershipKind.Student, IsActive: true),
            new OfferingMembership(TeacherId, OfferingId, MembershipKind.Teacher, IsActive: true)
        });

        var eligibility = new InMemoryEligibilityProvider()
            .Add(OfferingId, GroupV1, StudentId)
            .Add(OfferingId, GroupV1, SecondStudentId)
            .Add(OfferingId, GroupV2, OtherGroupStudentId);

        var sessions = new InMemoryTeachingSessionReader();
        var attendance = new InMemoryAttendanceRepository();
        var start = new DateTime(2026, 10, 5, 10, 0, 0);

        // Grupa V1: 7 održanih termina (stanja demo studenta i drugog studenta).
        var v1 = new (AttendanceState? Demo, AttendanceState? Second)[]
        {
            (AttendanceState.Prisutan, AttendanceState.Prisutan),
            (AttendanceState.Prisutan, AttendanceState.Odsutan),
            (AttendanceState.Prisutan, AttendanceState.Prisutan),
            (AttendanceState.Prisutan, AttendanceState.Prisutan),
            (AttendanceState.Odsutan, AttendanceState.Prisutan),
            (null, AttendanceState.Prisutan),
            (null, null)
        };

        foreach (var (demo, second) in v1)
        {
            var session = Held(sessions, GroupV1, ref start);
            var record = new SessionAttendance(session.Id);
            if (demo is { } d) record.Record(StudentId, d, TeacherId);
            if (second is { } s) record.Record(SecondStudentId, s, TeacherId);
            attendance.SaveAsync(record).GetAwaiter().GetResult();
        }

        // Otkazan termin grupe V1: ne računa se.
        var cancelled = NewSession(GroupV1, ref start);
        cancelled.Cancel();
        sessions.Add(cancelled);

        // Dva termina grupe V2: demo student nije podoban.
        for (var i = 0; i < 2; i++)
        {
            var session = Held(sessions, GroupV2, ref start);
            var record = new SessionAttendance(session.Id);
            record.Record(OtherGroupStudentId, AttendanceState.Prisutan, TeacherId);
            attendance.SaveAsync(record).GetAwaiter().GetResult();
        }

        return new Stores(sessions, eligibility, attendance, memberships);
    }

    private static TeachingSession Held(InMemoryTeachingSessionReader sessions, Guid groupId, ref DateTime start)
    {
        var session = NewSession(groupId, ref start);
        session.MarkHeld();
        sessions.Add(session);
        return session;
    }

    private static TeachingSession NewSession(Guid groupId, ref DateTime start)
    {
        var session = new TeachingSession(
            Guid.NewGuid(), "Vežbe", OfferingId, groupId, start, start.AddMinutes(90), "A1");
        start = start.AddDays(7);
        return session;
    }
}

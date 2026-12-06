using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;
using Domain.Attendance;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Spisak kroz aplikaciju poštuje pravila podobnosti iz sprinta 3 (ST-032, ADR-0005).
/// </summary>
[TestFixture]
public sealed class AttendanceSheetWholeOfferingApiTests
{
    private static readonly DateTime Start = new(2026, 11, 7, 10, 0, 0);

    [Test]
    public async Task WholeOfferingSession_ListsStudentsOfBothGroups()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var ana = Guid.NewGuid();
        var marko = Guid.NewGuid();
        api.Eligibility.Add(offering, Guid.NewGuid(), ana).Add(offering, Guid.NewGuid(), marko);
        var session = await api.AddSessionAsync(offering, null, Start, SessionState.Odrzan);
        using var client = api.SignedIn();

        var sheet = await client.GetFromJsonAsync<AttendanceSheetResponse>(
            $"/sessions/{session.Id}/attendance");

        Assert.That(sheet!.Students.Select(s => s.StudentId), Is.EquivalentTo(new[] { ana, marko }));
    }

    [Test]
    public async Task StudentWhoJoinedAfterSession_IsNotListed()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var v1 = Guid.NewGuid();
        var ana = Guid.NewGuid();
        var lateStudent = Guid.NewGuid();
        api.Eligibility
            .Add(offering, v1, ana)
            .Add(offering, v1, lateStudent, new MembershipPeriod(Start.AddDays(1)));
        var session = await api.AddSessionAsync(offering, v1, Start, SessionState.Odrzan);
        using var client = api.SignedIn();

        var sheet = await client.GetFromJsonAsync<AttendanceSheetResponse>(
            $"/sessions/{session.Id}/attendance");

        Assert.That(sheet!.Students.Select(s => s.StudentId), Is.EqualTo(new[] { ana }));
    }
}

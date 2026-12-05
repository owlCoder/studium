using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;
using Domain.Attendance;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Nastavnik kroz aplikaciju upisuje Prisutan za podobnog studenta (ST-032).
/// </summary>
[TestFixture]
public sealed class RecordAttendanceApiTests
{
    [Test]
    public async Task EligibleStudent_IsRecordedAsPresent()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var v1 = Guid.NewGuid();
        var ana = Guid.NewGuid();
        api.Eligibility.Add(offering, v1, ana);
        var session = await api.AddSessionAsync(
            offering, v1, new DateTime(2026, 11, 7, 10, 0, 0), SessionState.Odrzan);
        using var client = api.SignedIn();

        var response = await client.PutAsJsonAsync(
            $"/sessions/{session.Id}/attendance/{ana}", new RecordAttendanceRequest("Prisutan", null));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var entry = await response.Content.ReadFromJsonAsync<AttendanceEntryResponse>();
        Assert.That(entry!.State, Is.EqualTo("Prisutan"));
        var saved = await api.Attendance.GetAsync(session.Id);
        Assert.That(saved!.StateOf(ana), Is.EqualTo(AttendanceState.Prisutan));
    }
}

using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;
using Domain.Attendance;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Ponovljen unos kroz aplikaciju menja isti zapis (ST-032).
/// Primer iz specifikacije: Ana je uneta kao Odsutan, pa kao Prisutan.
/// </summary>
[TestFixture]
public sealed class RecordAttendanceRepeatedApiTests
{
    [Test]
    public async Task AnaAbsentThenPresent_LeavesOneRecordPresent()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var ana = Guid.NewGuid();
        api.Eligibility.Add(offering, null, ana);
        var session = await api.AddSessionAsync(
            offering, null, new DateTime(2026, 11, 7, 10, 0, 0), SessionState.Odrzan);
        using var client = api.SignedIn();
        var url = $"/sessions/{session.Id}/attendance/{ana}";

        await client.PutAsJsonAsync(url, new RecordAttendanceRequest("Odsutan", null));
        await client.PutAsJsonAsync(url, new RecordAttendanceRequest("Prisutan", null));

        var saved = await api.Attendance.GetAsync(session.Id);
        Assert.Multiple(() =>
        {
            Assert.That(saved!.Records, Has.Count.EqualTo(1));
            Assert.That(saved.StateOf(ana), Is.EqualTo(AttendanceState.Prisutan));
        });
    }
}

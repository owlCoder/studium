using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;
using Domain.Attendance;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Unos za studenta koji nije podoban se odbija, a raniji zapisi ostaju (ST-032).
/// </summary>
[TestFixture]
public sealed class RecordAttendanceNotEligibleApiTests
{
    [Test]
    public async Task NotEligibleStudent_IsRejected_EarlierRecordsStay()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var v1 = Guid.NewGuid();
        var ana = Guid.NewGuid();
        var studentOfV2 = Guid.NewGuid();
        api.Eligibility.Add(offering, v1, ana).Add(offering, Guid.NewGuid(), studentOfV2);
        var session = await api.AddSessionAsync(
            offering, v1, new DateTime(2026, 11, 7, 10, 0, 0), SessionState.Odrzan);
        using var client = api.SignedIn();
        await client.PutAsJsonAsync(
            $"/sessions/{session.Id}/attendance/{ana}", new RecordAttendanceRequest("Prisutan", null));

        var response = await client.PutAsJsonAsync(
            $"/sessions/{session.Id}/attendance/{studentOfV2}", new RecordAttendanceRequest("Prisutan", null));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await TeachingApi.DetailOf(response), Is.EqualTo("Student nije podoban za ovaj termin."));
        var saved = await api.Attendance.GetAsync(session.Id);
        Assert.Multiple(() =>
        {
            Assert.That(saved!.Records, Has.Count.EqualTo(1));
            Assert.That(saved.StateOf(ana), Is.EqualTo(AttendanceState.Prisutan));
        });
    }
}

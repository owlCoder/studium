using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Unos prisustva za planiran termin se odbija (ST-032).
/// </summary>
[TestFixture]
public sealed class RecordAttendancePlannedApiTests
{
    [Test]
    public async Task PlannedSession_IsRejected()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var ana = Guid.NewGuid();
        api.Eligibility.Add(offering, null, ana);
        var session = await api.AddSessionAsync(offering, null, new DateTime(2026, 11, 7, 10, 0, 0));
        using var client = api.SignedIn();

        var response = await client.PutAsJsonAsync(
            $"/sessions/{session.Id}/attendance/{ana}", new RecordAttendanceRequest("Odsutan", null));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await api.Attendance.GetAsync(session.Id), Is.Null);
    }
}

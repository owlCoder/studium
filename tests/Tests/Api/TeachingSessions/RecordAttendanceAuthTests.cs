using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Prisustvo se ne unosi bez prijave (ST-032).
/// </summary>
[TestFixture]
public sealed class RecordAttendanceAuthTests
{
    [Test]
    public async Task WithoutSignIn_IsUnauthorizedAndNothingIsSaved()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var ana = Guid.NewGuid();
        api.Eligibility.Add(offering, null, ana);
        var session = await api.AddSessionAsync(
            offering, null, new DateTime(2026, 11, 7, 10, 0, 0), SessionState.Odrzan);
        using var client = api.Anonymous();

        var response = await client.PutAsJsonAsync(
            $"/sessions/{session.Id}/attendance/{ana}", new RecordAttendanceRequest("Prisutan", null));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await api.Attendance.GetAsync(session.Id), Is.Null);
    }
}

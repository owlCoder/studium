using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Unos prisustva za otkazan termin se odbija i ne pravi zapis (ST-032).
/// </summary>
[TestFixture]
public sealed class RecordAttendanceCancelledApiTests
{
    [Test]
    public async Task CancelledSession_IsRejectedAndNothingIsSaved()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var ana = Guid.NewGuid();
        api.Eligibility.Add(offering, null, ana);
        var session = await api.AddSessionAsync(
            offering, null, new DateTime(2026, 11, 7, 10, 0, 0), SessionState.Otkazan);
        using var client = api.SignedIn();

        var response = await client.PutAsJsonAsync(
            $"/sessions/{session.Id}/attendance/{ana}", new RecordAttendanceRequest("Prisutan", null));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await TeachingApi.DetailOf(response),
            Is.EqualTo("Prisustvo se unosi samo za održan termin."));
        Assert.That(await api.Attendance.GetAsync(session.Id), Is.Null);
    }
}

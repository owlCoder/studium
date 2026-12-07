using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Napomena je opciona (ST-032).
/// </summary>
[TestFixture]
public sealed class RecordAttendanceWithoutNoteApiTests
{
    [Test]
    public async Task EntryWithoutNote_Succeeds()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var ana = Guid.NewGuid();
        api.Eligibility.Add(offering, null, ana);
        var session = await api.AddSessionAsync(
            offering, null, new DateTime(2026, 11, 7, 10, 0, 0), SessionState.Odrzan);
        using var client = api.SignedIn();

        var response = await client.PutAsJsonAsync(
            $"/sessions/{session.Id}/attendance/{ana}", new RecordAttendanceRequest("Odsutan", null));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var entry = await response.Content.ReadFromJsonAsync<AttendanceEntryResponse>();
        Assert.That(entry!.Note, Is.Empty);
    }
}

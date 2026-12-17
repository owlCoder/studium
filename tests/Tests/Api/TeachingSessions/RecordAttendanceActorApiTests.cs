using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Uz prisustvo se čuva napomena i prijavljeni nastavnik kao izvršilac (ST-032).
/// Izvršilac poslat u zahtevu se ignoriše.
/// </summary>
[TestFixture]
public sealed class RecordAttendanceActorApiTests
{
    [Test]
    public async Task NoteIsTrimmed_AndActorComesFromSignIn()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var ana = Guid.NewGuid();
        var someoneElse = Guid.NewGuid();
        api.Eligibility.Add(offering, null, ana);
        var session = await api.AddSessionAsync(
            offering, null, new DateTime(2026, 11, 7, 10, 0, 0), SessionState.Odrzan);
        using var client = api.SignedIn();

        var response = await client.PutAsJsonAsync($"/sessions/{session.Id}/attendance/{ana}", new
        {
            state = "Prisutan",
            note = "  Kasnila 10 minuta  ",
            actorId = someoneElse,
            recordedBy = someoneElse,
        });

        var entry = await response.Content.ReadFromJsonAsync<AttendanceEntryResponse>();
        var record = (await api.Attendance.GetAsync(session.Id))!.Records.Single();
        Assert.Multiple(() =>
        {
            Assert.That(entry!.Note, Is.EqualTo("Kasnila 10 minuta"));
            Assert.That(entry.RecordedBy, Is.EqualTo(api.TeacherId));
            Assert.That(record.ActorId, Is.EqualTo(api.TeacherId));
            Assert.That(record.Note, Is.EqualTo("Kasnila 10 minuta"));
        });
    }
}

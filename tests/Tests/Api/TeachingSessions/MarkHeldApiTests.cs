using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Planiran termin se kroz aplikaciju označava kao održan (ST-031).
/// </summary>
[TestFixture]
public sealed class MarkHeldApiTests
{
    [Test]
    public async Task PlannedSession_BecomesHeld()
    {
        using var api = new TeachingApi();
        var session = await api.AddSessionAsync(Guid.NewGuid(), null, new DateTime(2026, 11, 7, 10, 0, 0));
        using var client = api.SignedIn();

        var response = await client.PostAsync($"/sessions/{session.Id}/held", null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await response.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.That(body!.State, Is.EqualTo("Odrzan"));
        Assert.That((await api.Sessions.GetByIdAsync(session.Id))!.State, Is.EqualTo(SessionState.Odrzan));
    }
}

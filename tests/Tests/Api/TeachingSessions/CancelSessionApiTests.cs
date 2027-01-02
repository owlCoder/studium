using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Planiran termin se kroz aplikaciju otkazuje i ostaje u istoriji (ST-031).
/// </summary>
[TestFixture]
public sealed class CancelSessionApiTests
{
    [Test]
    public async Task PlannedSession_BecomesCancelledAndStaysSaved()
    {
        using var api = new TeachingApi();
        var session = await api.AddSessionAsync(Guid.NewGuid(), null, new DateTime(2026, 11, 7, 10, 0, 0));
        using var client = api.SignedIn();

        var response = await client.PostAsync($"/sessions/{session.Id}/cancel", null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await response.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.That(body!.State, Is.EqualTo("Otkazan"));
        var saved = await api.Sessions.GetByIdAsync(session.Id);
        Assert.That(saved, Is.Not.Null, "Otkazan termin se ne briše.");
        Assert.That(saved!.State, Is.EqualTo(SessionState.Otkazan));
    }
}

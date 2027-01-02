using System.Net;
using NUnit.Framework;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Otkazan termin se ne može označiti kao održan i ostaje Otkazan (ST-031).
/// </summary>
[TestFixture]
public sealed class MarkHeldCancelledApiTests
{
    [Test]
    public async Task CancelledSession_CannotBecomeHeld()
    {
        using var api = new TeachingApi();
        var session = await api.AddSessionAsync(
            Guid.NewGuid(), null, new DateTime(2026, 11, 7, 10, 0, 0), SessionState.Otkazan);
        using var client = api.SignedIn();

        var response = await client.PostAsync($"/sessions/{session.Id}/held", null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await TeachingApi.DetailOf(response),
            Is.EqualTo("Otkazan termin se ne može označiti kao održan."));
        Assert.That((await api.Sessions.GetByIdAsync(session.Id))!.State, Is.EqualTo(SessionState.Otkazan));
    }
}

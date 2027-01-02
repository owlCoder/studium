using System.Net;
using NUnit.Framework;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Održan termin se ne može otkazati i ostaje Odrzan (ST-031).
/// </summary>
[TestFixture]
public sealed class CancelHeldSessionApiTests
{
    [Test]
    public async Task HeldSession_CannotBeCancelled()
    {
        using var api = new TeachingApi();
        var session = await api.AddSessionAsync(
            Guid.NewGuid(), null, new DateTime(2026, 11, 7, 10, 0, 0), SessionState.Odrzan);
        using var client = api.SignedIn();

        var response = await client.PostAsync($"/sessions/{session.Id}/cancel", null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await TeachingApi.DetailOf(response), Is.EqualTo("Održan termin se ne može otkazati."));
        Assert.That((await api.Sessions.GetByIdAsync(session.Id))!.State, Is.EqualTo(SessionState.Odrzan));
    }
}

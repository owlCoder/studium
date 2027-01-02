using System.Net;
using NUnit.Framework;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Stanje termina se ne menja bez prijave (ST-031).
/// </summary>
[TestFixture]
public sealed class SessionStateAuthTests
{
    [TestCase("held")]
    [TestCase("cancel")]
    public async Task WithoutSignIn_IsUnauthorizedAndSessionStaysPlanned(string action)
    {
        using var api = new TeachingApi();
        var session = await api.AddSessionAsync(Guid.NewGuid(), null, new DateTime(2026, 11, 7, 10, 0, 0));
        using var client = api.Anonymous();

        var response = await client.PostAsync($"/sessions/{session.Id}/{action}", null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await api.Sessions.GetByIdAsync(session.Id))!.State, Is.EqualTo(SessionState.Planiran));
    }
}

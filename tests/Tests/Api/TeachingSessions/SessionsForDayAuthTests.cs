using System.Net;
using NUnit.Framework;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Termini za izabrani dan se ne prikazuju bez prijave (ST-031).
/// </summary>
[TestFixture]
public sealed class SessionsForDayAuthTests
{
    [Test]
    public async Task WithoutSignIn_IsUnauthorized()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        await api.AddSessionAsync(offering, null, new DateTime(2026, 11, 7, 10, 0, 0));
        using var client = api.Anonymous();

        var response = await client.GetAsync($"/offerings/{offering}/sessions?date=2026-11-07");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
}

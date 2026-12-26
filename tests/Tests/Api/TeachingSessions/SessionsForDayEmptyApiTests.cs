using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Dan bez termina daje prazne liste, a ne grešku (ST-031).
/// </summary>
[TestFixture]
public sealed class SessionsForDayEmptyApiTests
{
    [Test]
    public async Task DayWithoutSessions_ReturnsEmptyLists()
    {
        using var api = new TeachingApi();
        using var client = api.SignedIn();

        var response = await client.GetAsync($"/offerings/{Guid.NewGuid()}/sessions?date=2026-11-07");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var result = await response.Content.ReadFromJsonAsync<SessionsForDayResponse>();
        Assert.Multiple(() =>
        {
            Assert.That(result!.Active, Is.Empty);
            Assert.That(result.Cancelled, Is.Empty);
        });
    }
}

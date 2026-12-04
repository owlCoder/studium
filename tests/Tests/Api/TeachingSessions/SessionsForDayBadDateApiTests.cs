using System.Net;
using NUnit.Framework;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Pretraga bez datuma ili sa neispravnim datumom se odbija (ST-031).
/// </summary>
[TestFixture]
public sealed class SessionsForDayBadDateApiTests
{
    [TestCase("")]
    [TestCase("?date=2026-13-45")]
    [TestCase("?date=sutra")]
    [TestCase("?date=07.11.2026")]
    [TestCase("?date=2026-11-7")]
    [TestCase("?date=2026-11-07T10:00")]
    public async Task MissingOrInvalidDate_IsBadRequest(string query)
    {
        using var api = new TeachingApi();
        using var client = api.SignedIn();

        var response = await client.GetAsync($"/offerings/{Guid.NewGuid()}/sessions{query}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}

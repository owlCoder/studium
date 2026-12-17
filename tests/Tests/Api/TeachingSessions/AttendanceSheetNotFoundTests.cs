using System.Net;
using NUnit.Framework;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Spisak za termin koji ne postoji (ST-032).
/// </summary>
[TestFixture]
public sealed class AttendanceSheetNotFoundTests
{
    [Test]
    public async Task UnknownSession_IsNotFound()
    {
        using var api = new TeachingApi();
        using var client = api.SignedIn();

        var response = await client.GetAsync($"/sessions/{Guid.NewGuid()}/attendance");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await TeachingApi.DetailOf(response), Is.EqualTo("Termin ne postoji."));
    }
}

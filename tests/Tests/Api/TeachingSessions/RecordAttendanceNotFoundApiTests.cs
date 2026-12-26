using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Unos prisustva za nepostojeći termin (ST-032).
/// </summary>
[TestFixture]
public sealed class RecordAttendanceNotFoundApiTests
{
    [Test]
    public async Task UnknownSession_IsNotFound()
    {
        using var api = new TeachingApi();
        using var client = api.SignedIn();

        var response = await client.PutAsJsonAsync(
            $"/sessions/{Guid.NewGuid()}/attendance/{Guid.NewGuid()}",
            new RecordAttendanceRequest("Prisutan", null));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await TeachingApi.DetailOf(response), Is.EqualTo("Termin ne postoji."));
    }
}

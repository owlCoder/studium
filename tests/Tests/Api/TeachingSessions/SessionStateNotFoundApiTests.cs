using System.Net;
using NUnit.Framework;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Promena stanja nepostojećeg termina daje jasan odgovor (ST-031).
/// </summary>
[TestFixture]
public sealed class SessionStateNotFoundApiTests
{
    [TestCase("held")]
    [TestCase("cancel")]
    public async Task UnknownSession_IsNotFound(string action)
    {
        using var api = new TeachingApi();
        using var client = api.SignedIn();

        var response = await client.PostAsync($"/sessions/{Guid.NewGuid()}/{action}", null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await TeachingApi.DetailOf(response), Is.EqualTo("Termin ne postoji."));
    }
}

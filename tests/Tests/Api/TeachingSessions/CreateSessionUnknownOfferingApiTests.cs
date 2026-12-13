using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Termin za nepostojeće izvođenje ili bez vrste nastave se odbija (ST-031).
/// </summary>
[TestFixture]
public sealed class CreateSessionUnknownOfferingApiTests
{
    private static readonly DateTime Start = new(2026, 11, 7, 10, 0, 0);

    [Test]
    public async Task UnknownOffering_IsRejected()
    {
        using var api = new TeachingApi();
        using var client = api.SignedIn();

        var response = await client.PostAsJsonAsync("/sessions", new CreateSessionRequest(
            "Vežbe", Guid.NewGuid(), null, Start, Start.AddMinutes(90), "Učionica 101"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await TeachingApi.DetailOf(response), Is.EqualTo("Izvođenje ne postoji."));
    }

    [Test]
    public async Task MissingKind_IsRejected()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        api.Offerings.AddOffering(offering);
        using var client = api.SignedIn();

        var response = await client.PostAsJsonAsync("/sessions", new CreateSessionRequest(
            null, offering, null, Start, Start.AddMinutes(90), "Učionica 101"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await TeachingApi.DetailOf(response), Is.EqualTo("Vrsta nastave je obavezna."));
    }
}

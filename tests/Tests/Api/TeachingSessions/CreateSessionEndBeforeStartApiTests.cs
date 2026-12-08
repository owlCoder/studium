using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Termin sa završetkom pre početka se odbija i ne čuva (ST-031).
/// Primer iz specifikacije: 10:00–09:30.
/// </summary>
[TestFixture]
public sealed class CreateSessionEndBeforeStartApiTests
{
    [Test]
    public async Task EndBeforeStart_IsRejectedAndNotSaved()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var v1 = Guid.NewGuid();
        api.Offerings.AddGroup(offering, v1);
        using var client = api.SignedIn();

        var response = await client.PostAsJsonAsync("/sessions", new CreateSessionRequest(
            "Vežbe", offering, v1,
            new DateTime(2026, 11, 7, 10, 0, 0), new DateTime(2026, 11, 7, 9, 30, 0),
            "Učionica 101"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await TeachingApi.DetailOf(response),
            Is.EqualTo("Završetak termina mora biti kasniji od početka."));
        Assert.That(await api.Sessions.ListByOfferingAndDateAsync(offering, new DateOnly(2026, 11, 7)),
            Is.Empty);
    }

    [Test]
    public async Task EndEqualToStart_IsRejected()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        api.Offerings.AddOffering(offering);
        using var client = api.SignedIn();
        var start = new DateTime(2026, 11, 7, 10, 0, 0);

        var response = await client.PostAsJsonAsync("/sessions", new CreateSessionRequest(
            "Vežbe", offering, null, start, start, "Učionica 101"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}

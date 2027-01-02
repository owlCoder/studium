using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Termin za grupu koja ne pripada izvođenju se odbija (ST-031).
/// </summary>
[TestFixture]
public sealed class CreateSessionWrongGroupApiTests
{
    [Test]
    public async Task GroupOfAnotherOffering_IsRejected()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var otherOffering = Guid.NewGuid();
        var groupOfOther = Guid.NewGuid();
        api.Offerings.AddOffering(offering).AddGroup(otherOffering, groupOfOther);
        using var client = api.SignedIn();

        var response = await client.PostAsJsonAsync("/sessions", new CreateSessionRequest(
            "Vežbe", offering, groupOfOther,
            new DateTime(2026, 11, 7, 10, 0, 0), new DateTime(2026, 11, 7, 11, 30, 0),
            "Učionica 101"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await TeachingApi.DetailOf(response), Is.EqualTo("Grupa ne pripada tom izvođenju."));
    }
}

using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Termin se ne može uneti bez prijave (ST-031).
/// </summary>
[TestFixture]
public sealed class CreateSessionAuthTests
{
    [Test]
    public async Task WithoutSignIn_IsUnauthorizedAndNotSaved()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        api.Offerings.AddOffering(offering);
        using var client = api.Anonymous();
        var start = new DateTime(2026, 11, 7, 10, 0, 0);

        var response = await client.PostAsJsonAsync("/sessions", new CreateSessionRequest(
            "Vežbe", offering, null, start, start.AddMinutes(90), "Učionica 101"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await api.Sessions.ListByOfferingAndDateAsync(offering, DateOnly.FromDateTime(start)),
            Is.Empty);
    }
}

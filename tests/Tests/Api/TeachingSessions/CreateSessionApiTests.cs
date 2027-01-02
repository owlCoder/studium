using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Unos ispravnog termina kroz aplikaciju (ST-031).
/// Primer iz specifikacije: Vežbe za V1 od 10:00 do 11:30.
/// </summary>
[TestFixture]
public sealed class CreateSessionApiTests
{
    [Test]
    public async Task ValidSession_IsCreatedAsPlanned()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var v1 = Guid.NewGuid();
        api.Offerings.AddGroup(offering, v1);
        using var client = api.SignedIn();

        var response = await client.PostAsJsonAsync("/sessions", new CreateSessionRequest(
            "Vežbe", offering, v1,
            new DateTime(2026, 11, 7, 10, 0, 0), new DateTime(2026, 11, 7, 11, 30, 0),
            "Učionica 101"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var session = await response.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.Multiple(() =>
        {
            Assert.That(session!.State, Is.EqualTo("Planiran"));
            Assert.That(session.Kind, Is.EqualTo("Vežbe"));
            Assert.That(session.GroupId, Is.EqualTo(v1));
            Assert.That(response.Headers.Location!.ToString(), Is.EqualTo($"/sessions/{session.Id}"));
        });
    }
}

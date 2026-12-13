using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Termin unet kroz aplikaciju ostaje sačuvan (ST-031).
/// </summary>
[TestFixture]
public sealed class CreateSessionSavedApiTests
{
    [Test]
    public async Task CreatedSession_IsFoundInStore()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        api.Offerings.AddOffering(offering);
        using var client = api.SignedIn();

        var response = await client.PostAsJsonAsync("/sessions", new CreateSessionRequest(
            "Predavanja", offering, null,
            new DateTime(2026, 11, 7, 10, 0, 0), new DateTime(2026, 11, 7, 11, 30, 0),
            "Amfiteatar"));
        var created = await response.Content.ReadFromJsonAsync<SessionResponse>();

        var saved = await api.Sessions.GetByIdAsync(created!.Id);

        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.TargetsWholeOffering, Is.True);
    }
}

using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;
using Tests.Api.TeachingSessions;

namespace Tests.Acceptance.ApiFlow;

/// <summary>
/// Ceo tok, prvi deo (ST-031): termin unet kroz aplikaciju se vidi među
/// terminima dana i može se označiti kao održan.
/// </summary>
[TestFixture]
public sealed class FlowCreateAndHoldAcceptanceTests
{
    [Test]
    public async Task CreatedSession_IsListedForDay_AndCanBeMarkedHeld()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var v1 = Guid.NewGuid();
        api.Offerings.AddGroup(offering, v1);
        using var client = api.SignedIn();

        var created = await FlowSteps.CreateVezbeAsync(client, offering, v1);
        var day = await FlowSteps.DayAsync(client, offering);
        var held = await FlowSteps.MarkHeldAsync(client, created.Id);

        Assert.That(day.Active.Select(s => s.Id), Is.EqualTo(new[] { created.Id }));
        Assert.That(held.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await held.Content.ReadFromJsonAsync<SessionResponse>())!.State, Is.EqualTo("Odrzan"));
    }
}

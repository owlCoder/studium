using System.Net;
using NUnit.Framework;
using Tests.Api.TeachingSessions;

namespace Tests.Acceptance.ApiFlow;

/// <summary>
/// Spisak za prisustvo postoji tek kada je termin održan (ST-031 i ST-032).
/// </summary>
[TestFixture]
public sealed class FlowPlannedSheetAcceptanceTests
{
    [Test]
    public async Task PlannedSession_HasNoSheetUntilMarkedHeld()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        api.Offerings.AddOffering(offering);
        api.Eligibility.Add(offering, null, Guid.NewGuid());
        using var client = api.SignedIn();
        var session = await FlowSteps.CreateVezbeAsync(client, offering, null);

        var beforeHeld = await FlowSteps.SheetAsync(client, session.Id);
        await FlowSteps.MarkHeldAsync(client, session.Id);
        var afterHeld = await FlowSteps.SheetAsync(client, session.Id);

        Assert.Multiple(() =>
        {
            Assert.That(beforeHeld.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(afterHeld.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        });
    }
}

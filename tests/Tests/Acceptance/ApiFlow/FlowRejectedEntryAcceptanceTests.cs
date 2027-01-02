using System.Net;
using NUnit.Framework;
using Tests.Api.TeachingSessions;

namespace Tests.Acceptance.ApiFlow;

/// <summary>
/// Odbijen zahtev ništa ne menja (ST-032): posle odbijenog unosa za
/// nepodobnog studenta spisak je isti kao pre.
/// </summary>
[TestFixture]
public sealed class FlowRejectedEntryAcceptanceTests
{
    [Test]
    public async Task RejectedEntry_LeavesSheetUnchanged()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var v1 = Guid.NewGuid();
        var ana = Guid.NewGuid();
        var marko = Guid.NewGuid();
        var studentOfV2 = Guid.NewGuid();
        api.Offerings.AddGroup(offering, v1);
        api.Eligibility.Add(offering, v1, ana).Add(offering, v1, marko).Add(offering, Guid.NewGuid(), studentOfV2);
        using var client = api.SignedIn();
        var session = await FlowSteps.CreateVezbeAsync(client, offering, v1);
        await FlowSteps.MarkHeldAsync(client, session.Id);
        await FlowSteps.RecordAsync(client, session.Id, ana, "Prisutan");
        var before = await (await FlowSteps.SheetAsync(client, session.Id)).Content.ReadAsStringAsync();

        var rejected = await FlowSteps.RecordAsync(client, session.Id, studentOfV2, "Prisutan");

        var after = await (await FlowSteps.SheetAsync(client, session.Id)).Content.ReadAsStringAsync();
        Assert.That(rejected.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(after, Is.EqualTo(before));
    }
}

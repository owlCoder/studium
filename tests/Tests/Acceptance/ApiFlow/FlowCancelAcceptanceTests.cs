using System.Net;
using NUnit.Framework;
using Tests.Api.TeachingSessions;

namespace Tests.Acceptance.ApiFlow;

/// <summary>
/// Otkazan termin kroz aplikaciju (ST-031 i ST-032): prelazi u listu
/// otkazanih, ostaje u istoriji i ne prima unos prisustva.
/// </summary>
[TestFixture]
public sealed class FlowCancelAcceptanceTests
{
    [Test]
    public async Task CancelledSession_MovesToHistory_AndRejectsAttendance()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var ana = Guid.NewGuid();
        api.Offerings.AddOffering(offering);
        api.Eligibility.Add(offering, null, ana);
        using var client = api.SignedIn();
        var session = await FlowSteps.CreateVezbeAsync(client, offering, null);

        var cancel = await FlowSteps.CancelAsync(client, session.Id);
        var day = await FlowSteps.DayAsync(client, offering);
        var entry = await FlowSteps.RecordAsync(client, session.Id, ana, "Prisutan");

        Assert.Multiple(() =>
        {
            Assert.That(cancel.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(day.Active, Is.Empty);
            Assert.That(day.Cancelled.Select(s => s.Id), Is.EqualTo(new[] { session.Id }));
            Assert.That(entry.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        });
    }
}

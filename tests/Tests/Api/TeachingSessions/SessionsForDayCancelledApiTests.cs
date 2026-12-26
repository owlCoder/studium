using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Otkazan termin je u istoriji, a ne među aktivnima (ST-031).
/// </summary>
[TestFixture]
public sealed class SessionsForDayCancelledApiTests
{
    [Test]
    public async Task CancelledSession_IsListedSeparatelyFromActive()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var day = new DateTime(2026, 11, 7);
        var planned = await api.AddSessionAsync(offering, null, day.AddHours(10));
        var held = await api.AddSessionAsync(offering, null, day.AddHours(12), SessionState.Odrzan);
        var cancelled = await api.AddSessionAsync(offering, null, day.AddHours(14), SessionState.Otkazan);
        using var client = api.SignedIn();

        var response = await client.GetAsync($"/offerings/{offering}/sessions?date=2026-11-07");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var result = await response.Content.ReadFromJsonAsync<SessionsForDayResponse>();
        Assert.Multiple(() =>
        {
            Assert.That(result!.Active.Select(s => s.Id), Is.EqualTo(new[] { planned.Id, held.Id }));
            Assert.That(result.Cancelled.Select(s => s.Id), Is.EqualTo(new[] { cancelled.Id }));
            Assert.That(result.Cancelled.Single().State, Is.EqualTo("Otkazan"));
        });
    }
}

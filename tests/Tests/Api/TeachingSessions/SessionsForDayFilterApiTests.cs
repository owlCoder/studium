using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Prikazuju se samo termini izabranog izvođenja i izabranog dana (ST-031).
/// </summary>
[TestFixture]
public sealed class SessionsForDayFilterApiTests
{
    [Test]
    public async Task SessionsOfOtherDayOrOffering_AreNotListed()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var day = new DateTime(2026, 11, 7);
        var wanted = await api.AddSessionAsync(offering, null, day.AddHours(10));
        await api.AddSessionAsync(offering, null, day.AddDays(1).AddHours(10));
        await api.AddSessionAsync(Guid.NewGuid(), null, day.AddHours(10));
        using var client = api.SignedIn();

        var result = await client.GetFromJsonAsync<SessionsForDayResponse>(
            $"/offerings/{offering}/sessions?date=2026-11-07");

        Assert.That(result!.Active.Select(s => s.Id), Is.EqualTo(new[] { wanted.Id }));
    }

    [Test]
    public async Task ActiveSessions_AreOrderedByStart()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var day = new DateTime(2026, 11, 7);
        var afternoon = await api.AddSessionAsync(offering, null, day.AddHours(14));
        var morning = await api.AddSessionAsync(offering, null, day.AddHours(8));
        using var client = api.SignedIn();

        var result = await client.GetFromJsonAsync<SessionsForDayResponse>(
            $"/offerings/{offering}/sessions?date=2026-11-07");

        Assert.That(result!.Active.Select(s => s.Id), Is.EqualTo(new[] { morning.Id, afternoon.Id }));
    }
}

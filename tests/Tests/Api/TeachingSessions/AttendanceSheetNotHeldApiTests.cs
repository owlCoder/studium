using System.Net;
using NUnit.Framework;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Za termin koji nije održan spisak se ne nudi, uz jasnu poruku (ST-032).
/// </summary>
[TestFixture]
public sealed class AttendanceSheetNotHeldApiTests
{
    [TestCase(SessionState.Planiran)]
    [TestCase(SessionState.Otkazan)]
    public async Task SessionNotHeld_IsRejectedWithMessage(SessionState state)
    {
        using var api = new TeachingApi();
        var session = await api.AddSessionAsync(
            Guid.NewGuid(), null, new DateTime(2026, 11, 7, 10, 0, 0), state);
        using var client = api.SignedIn();

        var response = await client.GetAsync($"/sessions/{session.Id}/attendance");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await TeachingApi.DetailOf(response),
            Is.EqualTo("Spisak podobnih se nudi samo za održan termin."));
    }
}

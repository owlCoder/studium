using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Prihvata se samo Prisutan ili Odsutan (ST-032). Neevidentirano nije unos.
/// </summary>
[TestFixture]
public sealed class RecordAttendanceInvalidStateApiTests
{
    [TestCase("Neevidentirano")]
    [TestCase("Kasni")]
    [TestCase("1")]
    [TestCase("")]
    [TestCase(null)]
    public async Task StateOtherThanPresentOrAbsent_IsBadRequest(string? state)
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var ana = Guid.NewGuid();
        api.Eligibility.Add(offering, null, ana);
        var session = await api.AddSessionAsync(
            offering, null, new DateTime(2026, 11, 7, 10, 0, 0), SessionState.Odrzan);
        using var client = api.SignedIn();

        var response = await client.PutAsJsonAsync(
            $"/sessions/{session.Id}/attendance/{ana}", new RecordAttendanceRequest(state, null));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await TeachingApi.DetailOf(response),
            Is.EqualTo("Evidencija mora biti Prisutan ili Odsutan."));
        Assert.That(await api.Attendance.GetAsync(session.Id), Is.Null);
    }

    [Test]
    public async Task StateName_IsCaseInsensitive()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var ana = Guid.NewGuid();
        api.Eligibility.Add(offering, null, ana);
        var session = await api.AddSessionAsync(
            offering, null, new DateTime(2026, 11, 7, 10, 0, 0), SessionState.Odrzan);
        using var client = api.SignedIn();

        var response = await client.PutAsJsonAsync(
            $"/sessions/{session.Id}/attendance/{ana}", new RecordAttendanceRequest("odsutan", null));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}

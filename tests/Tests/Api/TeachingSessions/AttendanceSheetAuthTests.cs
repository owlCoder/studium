using System.Net;
using NUnit.Framework;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Spisak za prisustvo se ne prikazuje bez prijave (ST-032).
/// </summary>
[TestFixture]
public sealed class AttendanceSheetAuthTests
{
    [Test]
    public async Task WithoutSignIn_IsUnauthorized()
    {
        using var api = new TeachingApi();
        var session = await api.AddSessionAsync(
            Guid.NewGuid(), null, new DateTime(2026, 11, 7, 10, 0, 0), SessionState.Odrzan);
        using var client = api.Anonymous();

        var response = await client.GetAsync($"/sessions/{session.Id}/attendance");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
}

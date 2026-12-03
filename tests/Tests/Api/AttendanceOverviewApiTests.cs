using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Authentication;
using Infrastructure.AttendanceOverview;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// ST-034: HTTP ugovor endpointa pregleda prisustva nad demo podacima
/// (<see cref="AttendanceOverviewDemoData"/>), sa demo prijavom (zaglavlje X-Demo-UserId).
/// </summary>
[TestFixture]
public sealed class AttendanceOverviewApiTests
{
    private static readonly Guid Offering = AttendanceOverviewDemoData.OfferingId;
    private static readonly Guid OtherOffering = Guid.Parse("03403400-0000-0000-0000-0000000000ff");

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static string MyUrl(Guid offering) => $"/offerings/{offering}/attendance/me";

    private static string GroupUrl(Guid offering) => $"/offerings/{offering}/attendance";

    // ── Lični pregled (US1, US3) ────────────────────────────────────────────

    [Test]
    public async Task GetMy_DemoStudent_ReturnsSpecificationExample()
    {
        LoginAs(AttendanceOverviewDemoData.StudentId);

        using var response = await _client.GetAsync(MyUrl(Offering));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var summary = body.GetProperty("summary");
        Assert.Multiple(() =>
        {
            Assert.That(summary.GetProperty("heldSessions").GetInt32(), Is.EqualTo(7));
            Assert.That(summary.GetProperty("present").GetInt32(), Is.EqualTo(4));
            Assert.That(summary.GetProperty("absent").GetInt32(), Is.EqualTo(1));
            Assert.That(summary.GetProperty("unrecorded").GetInt32(), Is.EqualTo(2));
            Assert.That(summary.GetProperty("percentageText").GetString(), Is.EqualTo("80%"));
            Assert.That(body.GetProperty("sessions").GetArrayLength(), Is.EqualTo(7));
            Assert.That(body.TryGetProperty("studentId", out _), Is.False);
        });
    }

    [Test]
    public async Task GetMy_DatesUseSpecificationFormat()
    {
        LoginAs(AttendanceOverviewDemoData.StudentId);

        using var response = await _client.GetAsync(MyUrl(Offering));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        var first = body.GetProperty("sessions")[0].GetProperty("startsAt").GetString();
        Assert.That(first, Is.EqualTo("05.10.2026. 10:00"));
    }

    // ── Zaštita (US4) ───────────────────────────────────────────────────────

    [Test]
    public async Task GetMy_WithoutIdentity_Returns401()
    {
        using var response = await _client.GetAsync(MyUrl(Offering));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task GetMy_QueryCannotSelectAnotherStudent()
    {
        // Drugi student traži podatke demo studenta preko parametra: dobija samo svoje.
        LoginAs(AttendanceOverviewDemoData.SecondStudentId);

        using var response = await _client.GetAsync(
            $"{MyUrl(Offering)}?studentId={AttendanceOverviewDemoData.StudentId}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.That(
            body.GetProperty("summary").GetProperty("percentageText").GetString(),
            Is.EqualTo("83,33%"));
    }

    [Test]
    public async Task GetMy_StudentOfAnotherOffering_Returns403()
    {
        LoginAs(AttendanceOverviewDemoData.StudentId);

        using var response = await _client.GetAsync(MyUrl(OtherOffering));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.That(body.GetProperty("message").GetString(), Is.EqualTo("Nedovoljno ovlašćenje."));
    }

    [Test]
    public async Task GetMy_Teacher_Returns403()
    {
        LoginAs(AttendanceOverviewDemoData.TeacherId);

        using var response = await _client.GetAsync(MyUrl(Offering));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    // ── Pregled grupe (US2) ─────────────────────────────────────────────────

    [Test]
    public async Task GetGroup_Teacher_ReturnsRowPerStudentOfGroup()
    {
        LoginAs(AttendanceOverviewDemoData.TeacherId);

        using var response = await _client.GetAsync(
            $"{GroupUrl(Offering)}?groupId={AttendanceOverviewDemoData.GroupV1}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var students = body.GetProperty("students").EnumerateArray()
            .Select(s => s.GetProperty("studentId").GetGuid())
            .ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(body.GetProperty("heldSessions").GetInt32(), Is.EqualTo(7));
            Assert.That(students, Is.EquivalentTo(new[]
            {
                AttendanceOverviewDemoData.StudentId,
                AttendanceOverviewDemoData.SecondStudentId
            }));
        });
    }

    [Test]
    public async Task GetGroup_NoHeldSessionsInPeriod_Returns200WithMessage()
    {
        LoginAs(AttendanceOverviewDemoData.TeacherId);

        using var response = await _client.GetAsync($"{GroupUrl(Offering)}?from=2027-01-01");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Multiple(() =>
        {
            Assert.That(body.GetProperty("heldSessions").GetInt32(), Is.EqualTo(0));
            Assert.That(body.GetProperty("message").GetString(), Is.EqualTo("Nema održanih termina"));
        });
    }

    [Test]
    public async Task GetGroup_PeriodEndBeforeStart_Returns400()
    {
        LoginAs(AttendanceOverviewDemoData.TeacherId);

        using var response = await _client.GetAsync($"{GroupUrl(Offering)}?from=2026-11-10&to=2026-11-01");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task GetGroup_Student_Returns403()
    {
        LoginAs(AttendanceOverviewDemoData.StudentId);

        using var response = await _client.GetAsync(GroupUrl(Offering));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task GetGroup_WithoutIdentity_Returns401()
    {
        using var response = await _client.GetAsync(GroupUrl(Offering));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    // ── Pomoćne funkcije ────────────────────────────────────────────────────

    private void LoginAs(Guid userId) =>
        _client.DefaultRequestHeaders.Add(DemoAuthHandler.UserHeader, userId.ToString());
}

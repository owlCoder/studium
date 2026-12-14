using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Termine i prisustvo izvođenja unose i menjaju samo nastavnici i asistenti angažovani
/// na tom izvođenju (ST-031, ST-032). Nastavnik drugog izvođenja i student dobijaju 403,
/// a ništa se ne menja.
/// </summary>
[TestFixture]
public sealed class TeachingAccessApiTests
{
    private static readonly DateTime Start = new(2026, 11, 7, 10, 0, 0);

    private TeachingApi _api = null!;
    private Guid _myOffering;
    private Guid _otherOffering;
    private Guid _otherTeacher;

    [SetUp]
    public void SetUp()
    {
        _api = new TeachingApi();
        _myOffering = Guid.NewGuid();
        _otherOffering = Guid.NewGuid();
        _api.Offerings.AddOffering(_myOffering);
        _api.Offerings.AddOffering(_otherOffering);

        // Nastavnik koji predaje samo na „svom” izvođenju.
        _otherTeacher = Guid.NewGuid();
        _api.Staff.Engage(_otherTeacher, _myOffering);
    }

    [TearDown]
    public void TearDown() => _api.Dispose();

    private static CreateSessionRequest Vezbe(Guid offering) =>
        new("Vežbe", offering, null, Start, Start.AddMinutes(90), "Učionica 101");

    private static async Task AssertForbidden(HttpResponseMessage response)
    {
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(await TeachingApi.DetailOf(response), Is.EqualTo(TeachingProblems.ForbiddenMessage));
    }

    [Test]
    public async Task Create_OnOwnOffering_IsSaved()
    {
        using var client = _api.SignedInAs(_otherTeacher);

        var response = await client.PostAsJsonAsync("/sessions", Vezbe(_myOffering));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }

    [Test]
    public async Task Create_OnOfferingTheUserDoesNotTeach_IsForbidden_AndNothingIsSaved()
    {
        using var client = _api.SignedInAs(_otherTeacher);

        var response = await client.PostAsJsonAsync("/sessions", Vezbe(_otherOffering));

        await AssertForbidden(response);
        Assert.That(await _api.Sessions.ListByOfferingAndDateAsync(_otherOffering, DateOnly.FromDateTime(Start)), Is.Empty);
    }

    [Test]
    public async Task Create_ByStudent_IsForbidden()
    {
        using var student = _api.SignedInAs(Guid.NewGuid());

        var response = await student.PostAsJsonAsync("/sessions", Vezbe(_myOffering));

        await AssertForbidden(response);
    }

    [Test]
    public async Task Create_ForUnknownOffering_ByUserWhoTeachesNothing_IsForbidden()
    {
        using var student = _api.SignedInAs(Guid.NewGuid());

        var response = await student.PostAsJsonAsync("/sessions", Vezbe(Guid.NewGuid()));

        await AssertForbidden(response);
    }

    [Test]
    public async Task Create_WithInvalidData_IsStill400_BeforeAccessIsChecked()
    {
        using var student = _api.SignedInAs(Guid.NewGuid());

        var response = await student.PostAsJsonAsync("/sessions",
            new CreateSessionRequest("Vežbe", _otherOffering, null, null, Start, "Učionica 101"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [TestCase("held")]
    [TestCase("cancel")]
    public async Task StateChange_OnOtherOffering_IsForbidden_AndSessionIsUnchanged(string action)
    {
        var session = await _api.AddSessionAsync(_otherOffering, null, Start);
        using var client = _api.SignedInAs(_otherTeacher);

        var response = await client.PostAsync($"/sessions/{session.Id}/{action}", null);

        await AssertForbidden(response);
        var stored = await _api.Sessions.GetByIdAsync(session.Id);
        Assert.That(stored!.State, Is.EqualTo(SessionState.Planiran));
    }

    [TestCase("held", SessionState.Odrzan)]
    [TestCase("cancel", SessionState.Otkazan)]
    public async Task StateChange_OnOwnOffering_Works(string action, SessionState expected)
    {
        var session = await _api.AddSessionAsync(_myOffering, null, Start);
        using var client = _api.SignedInAs(_otherTeacher);

        var response = await client.PostAsync($"/sessions/{session.Id}/{action}", null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var stored = await _api.Sessions.GetByIdAsync(session.Id);
        Assert.That(stored!.State, Is.EqualTo(expected));
    }

    [Test]
    public async Task UnknownSession_IsStill404_ForAnySignedInUser()
    {
        using var student = _api.SignedInAs(Guid.NewGuid());

        var response = await student.PostAsync($"/sessions/{Guid.NewGuid()}/held", null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task AttendanceSheet_OfOtherOffering_IsForbidden()
    {
        var session = await _api.AddSessionAsync(_otherOffering, null, Start, SessionState.Odrzan);
        using var client = _api.SignedInAs(_otherTeacher);

        var response = await client.GetAsync($"/sessions/{session.Id}/attendance");

        await AssertForbidden(response);
    }

    [Test]
    public async Task AttendanceSheet_OfOwnOffering_IsShown()
    {
        var session = await _api.AddSessionAsync(_myOffering, null, Start, SessionState.Odrzan);
        using var client = _api.SignedInAs(_otherTeacher);

        var response = await client.GetAsync($"/sessions/{session.Id}/attendance");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task RecordAttendance_ByStudentForHimself_IsForbidden_AndNothingIsSaved()
    {
        var group = Guid.NewGuid();
        var student = Guid.NewGuid();
        _api.Eligibility.Add(_myOffering, group, student);
        var session = await _api.AddSessionAsync(_myOffering, group, Start, SessionState.Odrzan);
        using var client = _api.SignedInAs(student);

        var response = await client.PutAsJsonAsync(
            $"/sessions/{session.Id}/attendance/{student}", new RecordAttendanceRequest("Prisutan", null));

        await AssertForbidden(response);
        var saved = await _api.Attendance.GetAsync(session.Id);
        Assert.That(saved?.Records ?? [], Is.Empty);
    }

    [Test]
    public async Task RecordAttendance_ByTeacherOfOwnOffering_IsSaved()
    {
        var group = Guid.NewGuid();
        var student = Guid.NewGuid();
        _api.Eligibility.Add(_myOffering, group, student);
        var session = await _api.AddSessionAsync(_myOffering, group, Start, SessionState.Odrzan);
        using var client = _api.SignedInAs(_otherTeacher);

        var response = await client.PutAsJsonAsync(
            $"/sessions/{session.Id}/attendance/{student}", new RecordAttendanceRequest("Prisutan", null));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task SessionsForDay_NeedsOnlySignIn()
    {
        using var student = _api.SignedInAs(Guid.NewGuid());

        var response = await student.GetAsync($"/offerings/{_myOffering}/sessions?date=2026-11-07");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}

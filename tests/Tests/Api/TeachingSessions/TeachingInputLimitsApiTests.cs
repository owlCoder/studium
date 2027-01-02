using System.Net;
using System.Net.Http.Json;
using System.Text;
using Api.TeachingSessions;
using Domain.Attendance;
using Domain.TeachingSessions;
using NUnit.Framework;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Tehnička ograničenja ulaza za termine i prisustvo (ST-031, ST-032,
/// <see cref="TeachingInputLimits"/>): obavezan početak i završetak, godine 2000–2100,
/// najveća dužina vrste, mesta i napomene. Odbijen zahtev ništa ne čuva.
/// </summary>
[TestFixture]
public sealed class TeachingInputLimitsApiTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid GroupId = Guid.NewGuid();
    private static readonly DateTime Start = new(2026, 11, 7, 10, 0, 0);

    private TeachingApi _api = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _api = new TeachingApi();
        _api.Offerings.AddGroup(OfferingId, GroupId);
        _client = _api.SignedIn();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _api.Dispose();
    }

    private Task<HttpResponseMessage> CreateAsync(
        string kind = "Vežbe", string location = "Učionica 101", DateTime? start = null, DateTime? end = null) =>
        _client.PostAsJsonAsync("/sessions", new CreateSessionRequest(
            kind, OfferingId, GroupId, start ?? Start, end ?? (start ?? Start).AddMinutes(90), location));

    private async Task<int> SavedCountAsync(DateOnly day) =>
        (await _api.Sessions.ListByOfferingAndDateAsync(OfferingId, day)).Count;

    [TestCase("startsAt", "Početak termina je obavezan.")]
    [TestCase("endsAt", "Završetak termina je obavezan.")]
    public async Task MissingStartOrEnd_IsRejected_NotTakenAsYearOne(string missing, string message)
    {
        var fields = new Dictionary<string, object?>
        {
            ["kind"] = "Vežbe", ["offeringId"] = OfferingId, ["groupId"] = GroupId,
            ["startsAt"] = Start, ["endsAt"] = Start.AddMinutes(90), ["location"] = "U101",
        };
        fields.Remove(missing);

        var response = await _client.PostAsJsonAsync("/sessions", fields);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await TeachingApi.DetailOf(response), Is.EqualTo(message));
        Assert.That(await SavedCountAsync(DateOnly.MinValue), Is.Zero);
        Assert.That(await SavedCountAsync(DateOnly.FromDateTime(Start)), Is.Zero);
    }

    [TestCase(1)]
    [TestCase(1999)]
    [TestCase(2101)]
    [TestCase(9999)]
    public async Task YearOutsideRange_IsRejected_AndNotSaved(int year)
    {
        var start = new DateTime(year, 6, 1, 10, 0, 0);

        var response = await CreateAsync(start: start);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await TeachingApi.DetailOf(response), Is.EqualTo("Termin mora biti između 2000. i 2100. godine."));
        Assert.That(await SavedCountAsync(DateOnly.FromDateTime(start)), Is.Zero);
    }

    [TestCase(2000)]
    [TestCase(2100)]
    public async Task FirstAndLastAllowedYear_AreAccepted(int year)
    {
        var response = await CreateAsync(start: new DateTime(year, 6, 1, 10, 0, 0));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }

    [Test]
    public async Task EndInYearAfterRange_IsRejected()
    {
        var start = new DateTime(2100, 12, 31, 23, 0, 0);

        var response = await CreateAsync(start: start, end: start.AddHours(2));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [TestCase(TeachingInputLimits.KindMaxLength, HttpStatusCode.Created)]
    [TestCase(TeachingInputLimits.KindMaxLength + 1, HttpStatusCode.BadRequest)]
    public async Task KindLength_LimitIsInclusive(int length, HttpStatusCode expected)
    {
        var response = await CreateAsync(kind: new string('v', length));

        Assert.That(response.StatusCode, Is.EqualTo(expected));
    }

    [TestCase(TeachingInputLimits.LocationMaxLength, HttpStatusCode.Created)]
    [TestCase(TeachingInputLimits.LocationMaxLength + 1, HttpStatusCode.BadRequest)]
    public async Task LocationLength_LimitIsInclusive(int length, HttpStatusCode expected)
    {
        var response = await CreateAsync(location: new string('m', length));

        Assert.That(response.StatusCode, Is.EqualTo(expected));
    }

    [Test]
    public async Task TooLongNote_IsRejected_AndEarlierEntryStays()
    {
        var student = Guid.NewGuid();
        _api.Eligibility.Add(OfferingId, GroupId, student);
        var session = await _api.AddSessionAsync(OfferingId, GroupId, Start, SessionState.Odrzan);
        var url = $"/sessions/{session.Id}/attendance/{student}";
        await _client.PutAsJsonAsync(url, new RecordAttendanceRequest("Prisutan", "kasnio"));

        var response = await _client.PutAsJsonAsync(url,
            new RecordAttendanceRequest("Odsutan", new string('n', TeachingInputLimits.NoteMaxLength + 1)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await TeachingApi.DetailOf(response), Is.EqualTo("Napomena može imati najviše 1000 znakova."));
        var saved = (await _api.Attendance.GetAsync(session.Id))!.Records.Single();
        Assert.That(saved.State, Is.EqualTo(AttendanceState.Prisutan));
        Assert.That(saved.Note, Is.EqualTo("kasnio"));
    }

    [Test]
    public async Task NoteOfMaxLength_IsAccepted()
    {
        var student = Guid.NewGuid();
        _api.Eligibility.Add(OfferingId, GroupId, student);
        var session = await _api.AddSessionAsync(OfferingId, GroupId, Start, SessionState.Odrzan);

        var response = await _client.PutAsJsonAsync($"/sessions/{session.Id}/attendance/{student}",
            new RecordAttendanceRequest("Prisutan", new string('n', TeachingInputLimits.NoteMaxLength)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}

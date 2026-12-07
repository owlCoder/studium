using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;
using Domain.Attendance;
using Domain.TeachingSessions;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Primer iz specifikacije kroz aplikaciju (ST-032): od 20 podobnih uneto je 18,
/// a dva studenta su Neevidentirano, ne Odsutan.
/// </summary>
[TestFixture]
public sealed class AttendanceSheetExampleApiTests
{
    [Test]
    public async Task TwentyEligible_EighteenEntered_TwoUnrecorded()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var v1 = Guid.NewGuid();
        var students = Enumerable.Range(0, 20).Select(_ => Guid.NewGuid()).ToArray();
        foreach (var student in students)
            api.Eligibility.Add(offering, v1, student);

        var session = await api.AddSessionAsync(
            offering, v1, new DateTime(2026, 11, 7, 10, 0, 0), SessionState.Odrzan);
        var attendance = await api.Attendance.GetOrCreateAsync(session.Id);
        foreach (var student in students.Take(18))
            attendance.Record(student, AttendanceState.Prisutan, api.TeacherId);
        using var client = api.SignedIn();

        var response = await client.GetAsync($"/sessions/{session.Id}/attendance");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var sheet = await response.Content.ReadFromJsonAsync<AttendanceSheetResponse>();
        Assert.Multiple(() =>
        {
            Assert.That(sheet!.Eligible, Is.EqualTo(20));
            Assert.That(sheet.Entered, Is.EqualTo(18));
            Assert.That(sheet.Unrecorded, Is.EqualTo(2));
            Assert.That(sheet.Students.Where(s => s.State == "Neevidentirano").Select(s => s.StudentId),
                Is.EquivalentTo(students.Skip(18)));
            Assert.That(sheet.Students.Any(s => s.State == "Odsutan"), Is.False);
        });
    }
}

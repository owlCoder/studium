using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Api.TeachingSessions;
using Tests.Api.TeachingSessions;

namespace Tests.Acceptance.ApiFlow;

/// <summary>
/// Ceo tok kroz aplikaciju (ST-031 i ST-032): Vežbe za V1 od 10:00 do 11:30,
/// označene kao održane; od 20 podobnih uneto je 18, a dva su Neevidentirano.
/// </summary>
[TestFixture]
public sealed class FlowAttendanceSheetAcceptanceTests
{
    [Test]
    public async Task FromCreatingSession_ToSheetWithEighteenOfTwentyEntered()
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var v1 = Guid.NewGuid();
        api.Offerings.AddGroup(offering, v1);
        var students = Enumerable.Range(0, 20).Select(_ => Guid.NewGuid()).ToArray();
        foreach (var student in students)
            api.Eligibility.Add(offering, v1, student);
        using var client = api.SignedIn();

        var session = await FlowSteps.CreateVezbeAsync(client, offering, v1);
        await FlowSteps.MarkHeldAsync(client, session.Id);
        foreach (var (student, index) in students.Take(18).Select((s, i) => (s, i)))
        {
            var entry = await FlowSteps.RecordAsync(
                client, session.Id, student, index % 6 == 0 ? "Odsutan" : "Prisutan");
            Assert.That(entry.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        var response = await FlowSteps.SheetAsync(client, session.Id);

        var sheet = await response.Content.ReadFromJsonAsync<AttendanceSheetResponse>();
        Assert.Multiple(() =>
        {
            Assert.That(sheet!.Eligible, Is.EqualTo(20));
            Assert.That(sheet.Entered, Is.EqualTo(18));
            Assert.That(sheet.Unrecorded, Is.EqualTo(2));
            Assert.That(sheet.Students.Count(s => s.State == "Odsutan"), Is.EqualTo(3));
        });
    }
}

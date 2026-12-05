using System.Net;
using Infrastructure.Demo;
using NUnit.Framework;
using static Tests.Api.Sprint2TestSupport;

namespace Tests.Api;

/// <summary>Priča KG: pregled spiskova studenata po grupama (HTTP, stvarni composition root).</summary>
[TestFixture]
public class GroupRosterEndpointTests
{
    private const string Env = "Testing";
    private static readonly DateTime Jan = new(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Mar = new(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime May = new(2026, 5, 10, 0, 0, 0, DateTimeKind.Utc);

    private static string RosterUrl(Guid groupId) => $"/api/Groups/{groupId}/students";

    [Test]
    public async Task Roster_Anonymous_ReturnsUnauthorized()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(Anonymous(HttpMethod.Get, RosterUrl(DemoData.LecturesGroupId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Roster_UserWithRightsToAnotherGroup_ReturnsForbidden()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsGroupOwner(
            HttpMethod.Get, RosterUrl(DemoData.LecturesGroupId), DemoData.ExercisesGroupId));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Roster_UnknownGroup_ReturnsNotFound()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsAdmin(HttpMethod.Get, RosterUrl(Guid.NewGuid())));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Roster_OwnerOfGroup_SeesActiveFirst_AndActiveOnlyHidesEnded()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        var memberships = Memberships(factory);

        await SeedMembershipAsync(memberships, DemoData.LecturesGroupId, ThirdStudentId, Jan, Mar);
        await SeedMembershipAsync(memberships, DemoData.LecturesGroupId, DemoData.ActiveStudentId, May);

        var all = await client.SendAsync(AsGroupOwner(
            HttpMethod.Get, RosterUrl(DemoData.LecturesGroupId), DemoData.LecturesGroupId));
        var activeOnly = await client.SendAsync(AsGroupOwner(
            HttpMethod.Get, RosterUrl(DemoData.LecturesGroupId) + "?activeOnly=true", DemoData.LecturesGroupId));

        Assert.That(all.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using (var json = await ReadJsonAsync(all))
        {
            Assert.That(json.RootElement.GetProperty("groupName").GetString(), Is.EqualTo("Grupa 1"));
            var students = json.RootElement.GetProperty("students");
            Assert.That(students.GetArrayLength(), Is.EqualTo(2));
            Assert.That(students[0].GetProperty("studentId").GetGuid(), Is.EqualTo(DemoData.ActiveStudentId));
            Assert.That(students[1].GetProperty("studentId").GetGuid(), Is.EqualTo(ThirdStudentId));
            Assert.That(students[1].GetProperty("isActive").GetBoolean(), Is.False);
        }

        using (var json = await ReadJsonAsync(activeOnly))
        {
            var students = json.RootElement.GetProperty("students");
            Assert.That(students.GetArrayLength(), Is.EqualTo(1));
            Assert.That(students[0].GetProperty("studentId").GetGuid(), Is.EqualTo(DemoData.ActiveStudentId));
        }
    }

    [Test]
    public async Task RostersByCourse_Admin_SeesAllGroupsOfTheExecution_NotGroupsOfOtherCourses()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsAdmin(
            HttpMethod.Get, $"/api/Groups/courses/{DemoData.ErsCourseId}/students"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var json = await ReadJsonAsync(response);

        var ids = json.RootElement.EnumerateArray().Select(r => r.GetProperty("groupId").GetGuid()).ToList();
        Assert.That(ids, Is.EquivalentTo(new[]
        {
            DemoData.LecturesGroupId, DemoData.ExercisesGroupId, SecondLecturesGroupId, SecondExercisesGroupId
        }));
        Assert.That(ids, Does.Not.Contain(ForeignCourseGroupId));
    }

    [Test]
    public async Task RostersByCourse_NonAdmin_SeesOnlyOwnGroup()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsGroupOwner(
            HttpMethod.Get, $"/api/Groups/courses/{DemoData.ErsCourseId}/students", DemoData.ExercisesGroupId));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var json = await ReadJsonAsync(response);

        Assert.That(json.RootElement.GetArrayLength(), Is.EqualTo(1));
        Assert.That(json.RootElement[0].GetProperty("groupId").GetGuid(), Is.EqualTo(DemoData.ExercisesGroupId));
    }

    [Test]
    public async Task RostersByCourse_Anonymous_ReturnsUnauthorized()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(Anonymous(HttpMethod.Get, $"/api/Groups/courses/{DemoData.ErsCourseId}/students"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
}

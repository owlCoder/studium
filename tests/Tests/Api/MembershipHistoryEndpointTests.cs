using System.Net;
using Infrastructure.Demo;
using NUnit.Framework;
using static Tests.Api.Sprint2TestSupport;

namespace Tests.Api;

[TestFixture]
public class MembershipHistoryEndpointTests
{
    private const string Env = "Testing";
    private static readonly DateTime Jan = new(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Mar = new(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc);

    private static string HistoryUrl(Guid studentId) => $"/api/Groups/students/{studentId}/memberships";

    [Test]
    public async Task History_Anonymous_ReturnsUnauthorized()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(Anonymous(HttpMethod.Get, HistoryUrl(DemoData.ActiveStudentId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task History_AnotherStudent_ReturnsForbidden()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsUser(HttpMethod.Get, HistoryUrl(DemoData.ActiveStudentId), Guid.NewGuid()));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task History_StudentSeesOwnHistory_ActiveAndEnded_OldestFirst()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        var memberships = Memberships(factory);

        await SeedMembershipAsync(memberships, DemoData.ExercisesGroupId, DemoData.ActiveStudentId, Mar);
        await SeedMembershipAsync(memberships, DemoData.LecturesGroupId, DemoData.ActiveStudentId, Jan, Mar);

        var response = await client.SendAsync(AsUser(HttpMethod.Get, HistoryUrl(DemoData.ActiveStudentId), DemoData.ActiveStudentId));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var json = await ReadJsonAsync(response);
        var items = json.RootElement;

        Assert.That(items.GetArrayLength(), Is.EqualTo(2));
        Assert.That(items[0].GetProperty("groupId").GetGuid(), Is.EqualTo(DemoData.LecturesGroupId));
        Assert.That(items[0].GetProperty("isActive").GetBoolean(), Is.False);
        Assert.That(items[0].GetProperty("endDate").ValueKind, Is.Not.EqualTo(System.Text.Json.JsonValueKind.Null));
        Assert.That(items[1].GetProperty("groupId").GetGuid(), Is.EqualTo(DemoData.ExercisesGroupId));
        Assert.That(items[1].GetProperty("isActive").GetBoolean(), Is.True);
        Assert.That(items[1].GetProperty("endDate").ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.Null));
    }

    [Test]
    public async Task History_StudentWithoutMemberships_ReturnsEmptyList()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsAdmin(HttpMethod.Get, HistoryUrl(ThirdStudentId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var json = await ReadJsonAsync(response);
        Assert.That(json.RootElement.GetArrayLength(), Is.EqualTo(0));
    }

    [Test]
    public async Task History_RemovingStudentThroughApi_KeepsMembershipWithEndDate()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        var start = DateTime.UtcNow.AddDays(-5);
        var end = DateTime.UtcNow;

        var add = await client.SendAsync(AsAdmin(HttpMethod.Post, $"/api/Groups/{DemoData.LecturesGroupId}/students",
            new { StudentId = DemoData.ActiveStudentId, StartDate = start }));
        var remove = await client.SendAsync(AsAdmin(HttpMethod.Delete,
            $"/api/Groups/{DemoData.LecturesGroupId}/students/{DemoData.ActiveStudentId}",
            new { EndDate = end }));

        Assert.That(add.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(remove.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var history = await client.SendAsync(AsAdmin(HttpMethod.Get, HistoryUrl(DemoData.ActiveStudentId)));
        using var json = await ReadJsonAsync(history);

        Assert.That(json.RootElement.GetArrayLength(), Is.EqualTo(1));
        Assert.That(json.RootElement[0].GetProperty("isActive").GetBoolean(), Is.False);
    }
}
using System.Net;
using Domain.Entities;
using Infrastructure.Demo;
using NUnit.Framework;
using static Tests.Api.Sprint2TestSupport;

namespace Tests.Api;

[TestFixture]
public class GroupEditingEndpointTests
{
    private const string Env = "Testing";
    private static readonly DateTime Start = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime End = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

    private static string GroupUrl(Guid groupId) => $"/api/Groups/{groupId}";

    [Test]
    public async Task UpdateGroup_Anonymous_ReturnsUnauthorized()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(Anonymous(HttpMethod.Put, GroupUrl(DemoData.LecturesGroupId), new { Name = "Nova" }));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task UpdateGroup_UserWithRightsToAnotherGroup_ReturnsForbidden_AndNameUnchanged()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsGroupOwner(
            HttpMethod.Put, GroupUrl(DemoData.LecturesGroupId), DemoData.ExercisesGroupId, new { Name = "Tudja izmena" }));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        var group = await GroupRepository(factory).GetByIdAsync(DemoData.LecturesGroupId, CancellationToken.None);
        Assert.That(group!.Name, Is.EqualTo("Grupa 1"));
    }

    [Test]
    public async Task UpdateGroup_Admin_RenamesGroup_AndKeepsTypeAndCourse()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsAdmin(
            HttpMethod.Put, GroupUrl(DemoData.LecturesGroupId), new { Name = "  Grupa 1A  " }));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using var json = await ReadJsonAsync(response);
        Assert.That(json.RootElement.GetProperty("name").GetString(), Is.EqualTo("Grupa 1A"));

        var group = await GroupRepository(factory).GetByIdAsync(DemoData.LecturesGroupId, CancellationToken.None);
        Assert.That(group!.Name, Is.EqualTo("Grupa 1A"));
        Assert.That(group.Type, Is.EqualTo(GroupType.Predavanja));
        Assert.That(group.CourseId, Is.EqualTo(DemoData.ErsCourseId));
    }

    [Test]
    public async Task UpdateGroup_OwnerOfThatGroup_CanRename()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsGroupOwner(
            HttpMethod.Put, GroupUrl(DemoData.ExercisesGroupId), DemoData.ExercisesGroupId, new { Name = "Vezbe A" }));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task UpdateGroup_BlankName_ReturnsBadRequest_AndNameUnchanged(string name)
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsAdmin(
            HttpMethod.Put, GroupUrl(DemoData.LecturesGroupId), new { Name = name }));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var group = await GroupRepository(factory).GetByIdAsync(DemoData.LecturesGroupId, CancellationToken.None);
        Assert.That(group!.Name, Is.EqualTo("Grupa 1"));
    }

    [Test]
    public async Task UpdateGroup_UnknownGroup_ReturnsNotFound()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsAdmin(HttpMethod.Put, GroupUrl(Guid.NewGuid()), new { Name = "Nova" }));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task DeleteGroup_Anonymous_ReturnsUnauthorized()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(Anonymous(HttpMethod.Delete, GroupUrl(SecondLecturesGroupId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task DeleteGroup_UserWithRightsToAnotherGroup_ReturnsForbidden_AndGroupStays()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsGroupOwner(
            HttpMethod.Delete, GroupUrl(SecondLecturesGroupId), DemoData.LecturesGroupId));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(await GroupRepository(factory).GetByIdAsync(SecondLecturesGroupId, CancellationToken.None), Is.Not.Null);
    }

    [Test]
    public async Task DeleteGroup_GroupWithoutMembers_ReturnsOk_AndGroupIsGone()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsAdmin(HttpMethod.Delete, GroupUrl(SecondLecturesGroupId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await GroupRepository(factory).GetByIdAsync(SecondLecturesGroupId, CancellationToken.None), Is.Null);
    }

    [Test]
    public async Task DeleteGroup_WithActiveMember_ReturnsConflict_AndNothingChanges()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        var memberships = Memberships(factory);
        await SeedMembershipAsync(memberships, DemoData.LecturesGroupId, DemoData.ActiveStudentId, Start);

        var response = await client.SendAsync(AsAdmin(HttpMethod.Delete, GroupUrl(DemoData.LecturesGroupId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await GroupRepository(factory).GetByIdAsync(DemoData.LecturesGroupId, CancellationToken.None), Is.Not.Null);

        var active = await memberships.GetActiveByStudentIdAsync(DemoData.ActiveStudentId, CancellationToken.None);
        Assert.That(active.Select(m => m.GroupId), Is.EqualTo(new[] { DemoData.LecturesGroupId }));
    }

    [Test]
    public async Task DeleteGroup_WithOnlyEndedMemberships_ReturnsOk_AndHistoryIsRetained()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        var memberships = Memberships(factory);
        await SeedMembershipAsync(memberships, SecondLecturesGroupId, DemoData.ActiveStudentId, Start, End);

        var response = await client.SendAsync(AsAdmin(HttpMethod.Delete, GroupUrl(SecondLecturesGroupId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var history = await client.SendAsync(AsAdmin(
            HttpMethod.Get, $"/api/Groups/students/{DemoData.ActiveStudentId}/memberships"));
        Assert.That(history.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using var json = await ReadJsonAsync(history);
        Assert.That(json.RootElement.GetArrayLength(), Is.EqualTo(1));
        Assert.That(json.RootElement[0].GetProperty("groupId").GetGuid(), Is.EqualTo(SecondLecturesGroupId));
        Assert.That(json.RootElement[0].GetProperty("isActive").GetBoolean(), Is.False);
    }

    [Test]
    public async Task DeleteGroup_UnknownGroup_ReturnsNotFound()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsAdmin(HttpMethod.Delete, GroupUrl(Guid.NewGuid())));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}
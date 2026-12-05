using System.Net;
using Infrastructure.Demo;
using NUnit.Framework;
using static Tests.Api.Sprint2TestSupport;

namespace Tests.Api;


[TestFixture]
public class StudentGroupChangeEndpointTests
{
    private const string Env = "Testing";
    private static readonly DateTime Start = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime MoveDate = new(2026, 10, 15, 0, 0, 0, DateTimeKind.Utc);

    private static string MoveUrl(Guid studentId) => $"/api/Groups/students/{studentId}/move";

    private static object Body(Guid from, Guid to, DateTime? date = null) =>
        new { FromGroupId = from, ToGroupId = to, EffectiveDate = date ?? MoveDate };

    [Test]
    public async Task Move_Anonymous_ReturnsUnauthorized()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(Anonymous(
            HttpMethod.Post, MoveUrl(DemoData.ActiveStudentId), Body(DemoData.LecturesGroupId, SecondLecturesGroupId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Move_UserWhoOwnsOnlySourceGroup_ReturnsForbidden_AndNothingChanges()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        var memberships = Memberships(factory);
        await SeedMembershipAsync(memberships, DemoData.LecturesGroupId, DemoData.ActiveStudentId, Start);

        var response = await client.SendAsync(AsGroupOwner(
            HttpMethod.Post, MoveUrl(DemoData.ActiveStudentId), DemoData.LecturesGroupId,
            Body(DemoData.LecturesGroupId, SecondLecturesGroupId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        var all = await memberships.GetByStudentIdAsync(DemoData.ActiveStudentId, CancellationToken.None);
        Assert.That(all.Count, Is.EqualTo(1));
        Assert.That(all[0].IsActive, Is.True);
    }

    [Test]
    public async Task Move_BetweenGroupsOfSameType_EndsOldMembership_AndStartsNewOne()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        var memberships = Memberships(factory);
        await SeedMembershipAsync(memberships, DemoData.LecturesGroupId, DemoData.ActiveStudentId, Start);

        var response = await client.SendAsync(AsAdmin(
            HttpMethod.Post, MoveUrl(DemoData.ActiveStudentId), Body(DemoData.LecturesGroupId, SecondLecturesGroupId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var all = await memberships.GetByStudentIdAsync(DemoData.ActiveStudentId, CancellationToken.None);
        Assert.That(all.Count, Is.EqualTo(2));

        var old = all.Single(m => m.GroupId == DemoData.LecturesGroupId);
        var created = all.Single(m => m.GroupId == SecondLecturesGroupId);

        Assert.That(old.EndDate, Is.EqualTo(MoveDate));
        Assert.That(old.IsActive, Is.False);
        Assert.That(created.StartDate, Is.EqualTo(MoveDate));
        Assert.That(created.IsActive, Is.True);
    }

    [Test]
    public async Task Move_StudentKeepsMembershipOfOtherType_WhenMovingBetweenLecturesGroups()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        var memberships = Memberships(factory);
        await SeedMembershipAsync(memberships, DemoData.LecturesGroupId, DemoData.ActiveStudentId, Start);
        await SeedMembershipAsync(memberships, DemoData.ExercisesGroupId, DemoData.ActiveStudentId, Start);

        var response = await client.SendAsync(AsAdmin(
            HttpMethod.Post, MoveUrl(DemoData.ActiveStudentId), Body(DemoData.LecturesGroupId, SecondLecturesGroupId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var active = await memberships.GetActiveByStudentIdAsync(DemoData.ActiveStudentId, CancellationToken.None);
        Assert.That(active.Select(m => m.GroupId), Is.EquivalentTo(new[] { DemoData.ExercisesGroupId, SecondLecturesGroupId }));
    }

    [Test]
    public async Task Move_ToGroupOfTypeStudentAlreadyHasElsewhere_ReturnsConflict_AndNothingChanges()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        var memberships = Memberships(factory);
        await SeedMembershipAsync(memberships, DemoData.LecturesGroupId, DemoData.ActiveStudentId, Start);
        await SeedMembershipAsync(memberships, DemoData.ExercisesGroupId, DemoData.ActiveStudentId, Start);

        
        var response = await client.SendAsync(AsAdmin(
            HttpMethod.Post, MoveUrl(DemoData.ActiveStudentId), Body(DemoData.LecturesGroupId, SecondExercisesGroupId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));

        var active = await memberships.GetActiveByStudentIdAsync(DemoData.ActiveStudentId, CancellationToken.None);
        Assert.That(active.Select(m => m.GroupId), Is.EquivalentTo(new[] { DemoData.LecturesGroupId, DemoData.ExercisesGroupId }));
        Assert.That((await memberships.GetByStudentIdAsync(DemoData.ActiveStudentId, CancellationToken.None)).Count, Is.EqualTo(2));
    }

    [Test]
    public async Task Move_ToSameGroup_ReturnsBadRequest()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        await SeedMembershipAsync(Memberships(factory), DemoData.LecturesGroupId, DemoData.ActiveStudentId, Start);

        var response = await client.SendAsync(AsAdmin(
            HttpMethod.Post, MoveUrl(DemoData.ActiveStudentId), Body(DemoData.LecturesGroupId, DemoData.LecturesGroupId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Move_UnknownTargetGroup_ReturnsNotFound_AndOldMembershipStaysActive()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        var memberships = Memberships(factory);
        await SeedMembershipAsync(memberships, DemoData.LecturesGroupId, DemoData.ActiveStudentId, Start);

        var response = await client.SendAsync(AsAdmin(
            HttpMethod.Post, MoveUrl(DemoData.ActiveStudentId), Body(DemoData.LecturesGroupId, Guid.NewGuid())));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        var active = await memberships.GetActiveByStudentIdAsync(DemoData.ActiveStudentId, CancellationToken.None);
        Assert.That(active.Select(m => m.GroupId), Is.EqualTo(new[] { DemoData.LecturesGroupId }));
    }

    [Test]
    public async Task Move_UnknownSourceGroup_ReturnsNotFound()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsAdmin(
            HttpMethod.Post, MoveUrl(DemoData.ActiveStudentId), Body(Guid.NewGuid(), SecondLecturesGroupId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Move_StudentNotInSourceGroup_ReturnsNotFound_AndCreatesNothing()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        var memberships = Memberships(factory);

        var response = await client.SendAsync(AsAdmin(
            HttpMethod.Post, MoveUrl(DemoData.ActiveStudentId), Body(DemoData.LecturesGroupId, SecondLecturesGroupId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await memberships.GetByStudentIdAsync(DemoData.ActiveStudentId, CancellationToken.None), Is.Empty);
    }

    [Test]
    public async Task Move_StudentAlreadyInTargetGroup_ReturnsConflict()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        var memberships = Memberships(factory);
        await SeedMembershipAsync(memberships, DemoData.LecturesGroupId, DemoData.ActiveStudentId, Start);
        await SeedMembershipAsync(memberships, SecondLecturesGroupId, DemoData.ActiveStudentId, Start);

        var response = await client.SendAsync(AsAdmin(
            HttpMethod.Post, MoveUrl(DemoData.ActiveStudentId), Body(DemoData.LecturesGroupId, SecondLecturesGroupId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That((await memberships.GetActiveByStudentIdAsync(DemoData.ActiveStudentId, CancellationToken.None)).Count, Is.EqualTo(2));
    }

    [Test]
    public async Task Move_InactiveStudent_ReturnsConflict_AndNothingChanges()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        var memberships = Memberships(factory);
        await SeedMembershipAsync(memberships, DemoData.LecturesGroupId, DemoData.InactiveStudentId, Start);

        var response = await client.SendAsync(AsAdmin(
            HttpMethod.Post, MoveUrl(DemoData.InactiveStudentId), Body(DemoData.LecturesGroupId, SecondLecturesGroupId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        var active = await memberships.GetActiveByStudentIdAsync(DemoData.InactiveStudentId, CancellationToken.None);
        Assert.That(active.Select(m => m.GroupId), Is.EqualTo(new[] { DemoData.LecturesGroupId }));
    }

    [Test]
    public async Task Move_TargetGroupOfAnotherCourseExecution_ReturnsConflict_AndNothingChanges()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        var memberships = Memberships(factory);
        await SeedMembershipAsync(memberships, DemoData.LecturesGroupId, DemoData.ActiveStudentId, Start);

        var response = await client.SendAsync(AsAdmin(
            HttpMethod.Post, MoveUrl(DemoData.ActiveStudentId), Body(DemoData.LecturesGroupId, ForeignCourseGroupId)));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        var active = await memberships.GetActiveByStudentIdAsync(DemoData.ActiveStudentId, CancellationToken.None);
        Assert.That(active.Select(m => m.GroupId), Is.EqualTo(new[] { DemoData.LecturesGroupId }));
    }

    [Test]
    public async Task Move_EffectiveDateBeforeMembershipStart_ReturnsBadRequest_AndIsAtomic()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        var memberships = Memberships(factory);
        await SeedMembershipAsync(memberships, DemoData.LecturesGroupId, DemoData.ActiveStudentId, Start);

        var response = await client.SendAsync(AsAdmin(
            HttpMethod.Post, MoveUrl(DemoData.ActiveStudentId),
            Body(DemoData.LecturesGroupId, SecondLecturesGroupId, Start.AddDays(-1))));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        // Sve ili nista: staro clanstvo je i dalje aktivno, a novo nije napravljeno.
        var all = await memberships.GetByStudentIdAsync(DemoData.ActiveStudentId, CancellationToken.None);
        Assert.That(all.Count, Is.EqualTo(1));
        Assert.That(all[0].GroupId, Is.EqualTo(DemoData.LecturesGroupId));
        Assert.That(all[0].IsActive, Is.True);
    }

    [Test]
    public async Task Move_ThenHistory_ShowsBothMemberships()
    {
        using var factory = ApiTestHost.Create(Env, Standard());
        using var client = factory.CreateClient();
        await SeedMembershipAsync(Memberships(factory), DemoData.LecturesGroupId, DemoData.ActiveStudentId, Start);

        var move = await client.SendAsync(AsAdmin(
            HttpMethod.Post, MoveUrl(DemoData.ActiveStudentId), Body(DemoData.LecturesGroupId, SecondLecturesGroupId)));
        var history = await client.SendAsync(AsAdmin(
            HttpMethod.Get, $"/api/Groups/students/{DemoData.ActiveStudentId}/memberships"));

        Assert.That(move.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var json = await ReadJsonAsync(history);
        Assert.That(json.RootElement.GetArrayLength(), Is.EqualTo(2));
        Assert.That(json.RootElement[0].GetProperty("groupId").GetGuid(), Is.EqualTo(DemoData.LecturesGroupId));
        Assert.That(json.RootElement[0].GetProperty("isActive").GetBoolean(), Is.False);
        Assert.That(json.RootElement[1].GetProperty("groupId").GetGuid(), Is.EqualTo(SecondLecturesGroupId));
        Assert.That(json.RootElement[1].GetProperty("isActive").GetBoolean(), Is.True);
    }
}

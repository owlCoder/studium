using System.Net;
using Infrastructure.Demo;
using NUnit.Framework;
using static Tests.Api.Sprint2TestSupport;

namespace Tests.Api;

/// <summary>Priča AO: izmena ciljne publike sadržaja (HTTP; prikaz i izmena publike).</summary>
[TestFixture]
public class ContentAudienceChangeEndpointTests : AudienceEndpointTestBase
{
    [Test]
    public async Task Get_Anonymous_ReturnsUnauthorized()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.SendAsync(Anonymous(HttpMethod.Get, Url));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Get_UnknownContent_ReturnsNotFound()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsUser(HttpMethod.Get, $"/contents/{Guid.NewGuid()}/target-audience", _instructor));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Get_InstructorWhoCannotEditContent_ReturnsForbidden()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.SendAsync(AsUser(HttpMethod.Get, Url, Guid.NewGuid()));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Get_AudienceNeverSet_ReturnsWholeExecutionAsImplicitDefault()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var json = await GetAudienceAsync(client);

        Assert.That(json.RootElement.GetProperty("isForWholeCourseExecution").GetBoolean(), Is.True);
        Assert.That(json.RootElement.GetProperty("isExplicit").GetBoolean(), Is.False);
        Assert.That(GroupIds(json.RootElement), Is.Empty);
    }

    [Test]
    public async Task Change_ReplacesSelectedGroups()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        await SetAsync(client, Groups(DemoData.LecturesGroupId));
        var change = await SetAsync(client, Groups(SecondLecturesGroupId, DemoData.ExercisesGroupId));

        Assert.That(change.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var json = await GetAudienceAsync(client);
        Assert.That(json.RootElement.GetProperty("isForWholeCourseExecution").GetBoolean(), Is.False);
        Assert.That(GroupIds(json.RootElement), Is.EquivalentTo(new[] { SecondLecturesGroupId, DemoData.ExercisesGroupId }));
    }

    [Test]
    public async Task Change_FromGroupsToWholeExecution_ClearsGroupList()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        await SetAsync(client, Groups(DemoData.LecturesGroupId));
        var change = await SetAsync(client, Whole());

        Assert.That(change.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var json = await GetAudienceAsync(client);
        Assert.That(json.RootElement.GetProperty("isForWholeCourseExecution").GetBoolean(), Is.True);
        Assert.That(json.RootElement.GetProperty("isExplicit").GetBoolean(), Is.True);
        Assert.That(GroupIds(json.RootElement), Is.Empty);
    }

    [Test]
    public async Task Change_FromWholeExecutionToGroups_Works()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        await SetAsync(client, Whole());
        var change = await SetAsync(client, Groups(DemoData.ExercisesGroupId));

        Assert.That(change.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var json = await GetAudienceAsync(client);
        Assert.That(json.RootElement.GetProperty("isForWholeCourseExecution").GetBoolean(), Is.False);
        Assert.That(GroupIds(json.RootElement), Is.EqualTo(new[] { DemoData.ExercisesGroupId }));
    }

    [Test]
    public async Task Change_ToInvalidGroup_ReturnsConflict_AndKeepsPreviousAudience()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        await SetAsync(client, Groups(DemoData.LecturesGroupId));
        var change = await SetAsync(client, Groups(ForeignCourseGroupId));

        Assert.That(change.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        using var json = await GetAudienceAsync(client);
        Assert.That(GroupIds(json.RootElement), Is.EqualTo(new[] { DemoData.LecturesGroupId }));
    }

    [Test]
    public async Task Change_ToEmptyGroupList_ReturnsBadRequest_AndKeepsPreviousAudience()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        await SetAsync(client, Groups(DemoData.LecturesGroupId));
        var change = await SetAsync(client, Groups());

        Assert.That(change.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        using var json = await GetAudienceAsync(client);
        Assert.That(json.RootElement.GetProperty("isForWholeCourseExecution").GetBoolean(), Is.False);
        Assert.That(GroupIds(json.RootElement), Is.EqualTo(new[] { DemoData.LecturesGroupId }));
    }

    [Test]
    public async Task Change_ByInstructorWhoCannotEditContent_ReturnsForbidden_AndKeepsPreviousAudience()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        await SetAsync(client, Groups(DemoData.LecturesGroupId));
        var change = await client.SendAsync(AsUser(HttpMethod.Post, Url, Guid.NewGuid(), Whole()));

        Assert.That(change.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        using var json = await GetAudienceAsync(client);
        Assert.That(GroupIds(json.RootElement), Is.EqualTo(new[] { DemoData.LecturesGroupId }));
    }
}

using System.Net;
using Application.ContentAudience;
using Domain.Entities;
using Infrastructure.Demo;
using Infrastructure.Groups;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using static Tests.Api.Sprint2TestSupport;

namespace Tests.Api;

/// <summary>Priča NP: validacija ciljnih grupa sadržaja (HTTP, stvarni lookup grupa).</summary>
[TestFixture]
public class GroupLookupForAudienceEndpointTests : AudienceEndpointTestBase
{
    [Test]
    public async Task Set_GroupsOfTheContentExecution_ReturnsOk()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await SetAsync(client, Groups(DemoData.LecturesGroupId, DemoData.ExercisesGroupId));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Set_UnknownGroup_ReturnsConflict_AndStoresNothing()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await SetAsync(client, Groups(Guid.NewGuid()));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await StoredAudienceAsync(factory), Is.Null, "Odbijena publika ne sme biti sačuvana.");
    }

    [Test]
    public async Task Set_GroupOfAnotherExecution_ReturnsConflict()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await SetAsync(client, Groups(ForeignCourseGroupId));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task Set_ValidGroupTogetherWithForeignGroup_ReturnsConflict_AndStoresNothing()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await SetAsync(client, Groups(DemoData.LecturesGroupId, ForeignCourseGroupId));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await StoredAudienceAsync(factory), Is.Null, "Odbijena publika ne sme biti sačuvana.");
    }

    [Test]
    public async Task Set_EmptyGroupListWhenNotWholeExecution_ReturnsBadRequest()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await SetAsync(client, Groups());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Set_DuplicateGroupIds_AreStoredOnce()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await SetAsync(client, Groups(DemoData.LecturesGroupId, DemoData.LecturesGroupId));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var stored = await StoredAudienceAsync(factory);
        Assert.That(stored, Is.Not.Null);
        Assert.That(stored!.TargetGroupIds, Is.EqualTo(new[] { DemoData.LecturesGroupId }));
    }

    /* ---------------- Demo okruzenje: stvarna validacija, ne "uvek true" ---------------- */

    [Test]
    public async Task Development_DefaultWiring_RejectsRandomGroup_AndAcceptsDemoGroupOfDemoExecution()
    {
        // Bez zamene lookup-a: DemoContentLookup (samo Development) + stvarni lookup grupa.
        using var factory = ApiTestHost.Create("Development");
        using var client = factory.CreateClient();
        var content = Guid.NewGuid();
        var instructor = Guid.NewGuid();

        var random = await client.SendAsync(AsUser(
            HttpMethod.Post, $"/contents/{content}/target-audience", instructor, Groups(Guid.NewGuid())));
        var demo = await client.SendAsync(AsUser(
            HttpMethod.Post, $"/contents/{content}/target-audience", instructor, Groups(DemoData.LecturesGroupId)));

        Assert.That(random.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(demo.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public void AllEnvironments_RegisterRepositoryBackedGroupLookupForAudience()
    {
        foreach (var environment in new[] { "Development", "Testing", "Production" })
        {
            using var factory = ApiTestHost.Create(environment);

            Assert.That(
                factory.Services.GetRequiredService<IGroupLookupForAudience>(),
                Is.TypeOf<RepositoryGroupLookupForAudience>(),
                environment);
        }
    }

    /// <summary>
    /// Čita sačuvanu publiku direktno iz repozitorijuma servera. GET /contents/{id}/target-audience
    /// dolazi tek sa pričom AO, pa provere čuvanja ne zavise od nje.
    /// </summary>
    private Task<ContentTargetAudience?> StoredAudienceAsync(WebApplicationFactory<Program> factory) =>
        factory.Services.GetRequiredService<IContentTargetAudienceRepository>()
            .GetByContentIdAsync(_content, CancellationToken.None);
}

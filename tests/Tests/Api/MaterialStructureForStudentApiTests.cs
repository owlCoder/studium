using System.Net;
using Api.Authentication;
using Application.Access;
using Application.Materials;
using Domain.Materials;
using Infrastructure.Access;
using Infrastructure.Materials;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// ST-010, struktura za studenta: GET /offerings/{offeringId}/material-structure vraća stablo
/// samo studentu upisanom na izvođenje (ST-006).
/// </summary>
[TestFixture]
public sealed class MaterialStructureForStudentApiTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly Guid OtherStudentId = Guid.NewGuid();

    private WebApplicationFactory<Program> _factory = null!;

    [SetUp]
    public async Task SetUp()
    {
        var materials = new InMemoryMaterialRepository();
        var folder = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        var published = new Material(Guid.NewGuid(), OfferingId, "Zadaci", "", folder.Id);
        published.Publish();
        await materials.AddAsync(published);
        await materials.AddAsync(new Material(Guid.NewGuid(), OfferingId, "Skrivena skica", "", folder.Id));
        var withdrawn = new Material(Guid.NewGuid(), OfferingId, "Stari kolokvijum", "", folder.Id);
        withdrawn.Publish();
        withdrawn.Withdraw();
        await materials.AddAsync(withdrawn);

        // OtherStudentId je student nekog drugog izvođenja.
        var memberships = new InMemoryMembershipReader(
        [
            new OfferingMembership(StudentId, OfferingId, MembershipKind.Student, true),
            new OfferingMembership(OtherStudentId, Guid.NewGuid(), MembershipKind.Student, true)
        ]);

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IMaterialRepository>(materials);
                services.AddSingleton<IMembershipReader>(memberships);
            }));

        var folders = _factory.Services.GetRequiredService<IMaterialFolderRepository>();
        await folders.AddAsync(folder);
    }

    [TearDown]
    public void TearDown() => _factory.Dispose();

    private async Task<(HttpStatusCode Status, string Body)> GetStructureAsync(Guid? userId)
    {
        using var client = _factory.CreateClient();
        if (userId is not null)
            client.DefaultRequestHeaders.Add(DemoAuthHandler.UserHeader, userId.Value.ToString());

        var response = await client.GetAsync($"/offerings/{OfferingId}/material-structure");
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [Test]
    public async Task EnrolledStudent_GetsTreeWithoutHiddenMaterialsAndPublicationState()
    {
        var (status, body) = await GetStructureAsync(StudentId);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body, Does.Contain("\"folders\""));
            Assert.That(body, Does.Contain("Zadaci"));
            Assert.That(body, Does.Not.Contain("Skrivena skica"));
            Assert.That(body, Does.Not.Contain("Stari kolokvijum"));
            Assert.That(body, Does.Not.Contain("publicationState"));
        });
    }

    [Test]
    public async Task StudentOfAnotherOffering_IsForbidden()
    {
        var (status, body) = await GetStructureAsync(OtherStudentId);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(body, Does.Not.Contain("Zadaci"));
        });
    }

    [Test]
    public async Task WithoutIdentity_IsUnauthorized()
    {
        var (status, _) = await GetStructureAsync(userId: null);

        Assert.That(status, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
}

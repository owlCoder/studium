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
/// samo studentu upisanom na izvođenje (ST-006). Student drugog izvođenja strukturu ne dobija ni
/// direktnim pozivom, ni preko adrese za studenta ni preko adrese za nastavno osoblje.
/// </summary>
[TestFixture]
public sealed class MaterialStructureForStudentApiTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly Guid OtherStudentId = Guid.NewGuid();
    private static readonly Guid OtherOfferingId = Guid.NewGuid();
    private static readonly Guid EndedStudentId = Guid.NewGuid();
    private static readonly Guid TeacherId = Guid.NewGuid();

    private WebApplicationFactory<Program> _factory = null!;

    [SetUp]
    public async Task SetUp()
    {
        var store = new InMemoryMaterialStore();
        var materials = new InMemoryMaterialRepository(store);
        var folders = new InMemoryMaterialFolderRepository(store);
        var folder = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        await folders.AddAsync(folder);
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
            new OfferingMembership(OtherStudentId, OtherOfferingId, MembershipKind.Student, true),
            new OfferingMembership(EndedStudentId, OfferingId, MembershipKind.Student, false)
        ]);

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IMaterialRepository>(materials);
                services.AddSingleton<IMaterialFolderRepository>(folders);
                services.AddSingleton<IMembershipReader>(memberships);
                services.AddSingleton<IOfferingStaffChecker>(
                    new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]));
            }));
    }

    [TearDown]
    public void TearDown() => _factory.Dispose();

    private static string StudentUrl(Guid offeringId) => $"/offerings/{offeringId}/material-structure";

    private static string StaffUrl => $"/offerings/{OfferingId}/material-folders";

    private Task<(HttpStatusCode Status, string Body)> GetStructureAsync(Guid? userId) =>
        GetAsync(userId, StudentUrl(OfferingId));

    private async Task<(HttpStatusCode Status, string Body)> GetAsync(Guid? userId, string url)
    {
        using var client = _factory.CreateClient();
        if (userId is not null)
            client.DefaultRequestHeaders.Add(DemoAuthHandler.UserHeader, userId.Value.ToString());

        var response = await client.GetAsync(url);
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
            Assert.That(body, Does.Not.Contain("Vežbe"));
            Assert.That(body, Does.Not.Contain("Zadaci"));
        });
    }

    // Kontrola za naredni test: adresa za osoblje vraća strukturu onome ko na nju ima pravo.
    [Test]
    public async Task Teacher_GetsStructureOnStaffAddress()
    {
        var (status, body) = await GetAsync(TeacherId, StaffUrl);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body, Does.Contain("Zadaci"));
        });
    }

    // Direktan poziv adrese za nastavno osoblje: ni student drugog ni student istog izvođenja
    // ne dobijaju strukturu, pa ni nazive skrivenih materijala.
    [Test]
    public async Task Students_CallingStaffAddressDirectly_AreForbidden()
    {
        foreach (var studentId in new[] { OtherStudentId, StudentId })
        {
            var (status, body) = await GetAsync(studentId, StaffUrl);

            Assert.Multiple(() =>
            {
                Assert.That(status, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(body, Does.Not.Contain("Zadaci"));
                Assert.That(body, Does.Not.Contain("Skrivena skica"));
            });
        }
    }

    [Test]
    public async Task StudentOfAnotherOffering_OwnStructureHasNothingFromThisOffering()
    {
        var (status, body) = await GetAsync(OtherStudentId, StudentUrl(OtherOfferingId));

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body, Does.Not.Contain("Vežbe"));
            Assert.That(body, Does.Not.Contain("Zadaci"));
        });
    }

    [Test]
    public async Task StudentWithEndedEnrollment_IsForbidden()
    {
        var (status, body) = await GetStructureAsync(EndedStudentId);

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

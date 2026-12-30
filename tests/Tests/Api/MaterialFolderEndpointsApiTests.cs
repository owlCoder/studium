using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Authentication;
using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// ST-010, US-01, US-02 i US-04: HTTP ugovor za kreiranje fascikle u korenu izvođenja ili u
/// nadređenoj fascikli i za čitanje
/// strukture fascikli i materijala za nastavnika, preko celog API-ja sa
/// demo prijavom tima ST-006. Provera osoblja (ST-005) zamenjena je testnim adapterom.
/// </summary>
[TestFixture]
public sealed class MaterialFolderEndpointsApiTests
{
    private static readonly Guid TeacherId = Guid.Parse("7e7e7e7e-0000-0000-0000-000000000001");
    private static readonly Guid OfferingId = Guid.Parse("0ff0ff0f-0000-0000-0000-000000000001");
    private static readonly Guid OtherOfferingId = Guid.Parse("0ff0ff0f-0000-0000-0000-000000000002");

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddSingleton<IOfferingStaffChecker>(
                    new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]))));
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private Task<HttpResponseMessage> CreateAsync(Guid? userId, Guid offeringId, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/offerings/{offeringId}/material-folders")
        {
            Content = JsonContent.Create(body)
        };
        if (userId is not null)
            request.Headers.Add(DemoAuthHandler.UserHeader, userId.Value.ToString());
        return _client.SendAsync(request);
    }

    private Task<HttpResponseMessage> GetStructureAsync(Guid? userId, Guid offeringId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/offerings/{offeringId}/material-folders");
        if (userId is not null)
            request.Headers.Add(DemoAuthHandler.UserHeader, userId.Value.ToString());
        return _client.SendAsync(request);
    }

    // Upisuje direktno u skladište, da testovi strukture ne zavise od endpointa za kreiranje.
    private async Task AddFolderAsync(Guid id, Guid parentId, string name)
    {
        var folders = _factory.Services.GetRequiredService<IMaterialFolderRepository>();
        var added = await folders.AddAsync(new MaterialFolder(id, OfferingId, parentId, name, 0));
        Assert.That(added.IsSuccess, Is.True);
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync());

    private static async Task<string?> DetailAsync(HttpResponseMessage response)
    {
        using var body = await ReadJsonAsync(response);
        return body.RootElement.GetProperty("detail").GetString();
    }

    [Test]
    public async Task CreateFolder_Staff_Returns201WithFolderAndLocation()
    {
        await CreateAsync(TeacherId, OfferingId, new { name = "Predavanja" });

        var response = await CreateAsync(TeacherId, OfferingId, new { name = " Vežbe " });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        using var body = await ReadJsonAsync(response);
        var id = body.RootElement.GetProperty("id").GetGuid();
        Assert.Multiple(() =>
        {
            Assert.That(body.RootElement.GetProperty("name").GetString(), Is.EqualTo("Vežbe"));
            Assert.That(body.RootElement.GetProperty("sortOrder").GetInt32(), Is.EqualTo(1));
            Assert.That(response.Headers.Location!.ToString(),
                Is.EqualTo($"/offerings/{OfferingId}/material-folders/{id}"));
        });
    }

    [Test]
    public async Task CreateFolder_WithoutUser_Returns401()
    {
        var response = await CreateAsync(null, OfferingId, new { name = "Vežbe" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task CreateFolder_UserNotStaffOfOffering_Returns403()
    {
        var response = await CreateAsync(TeacherId, OtherOfferingId, new { name = "Vežbe" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(await DetailAsync(response),
            Is.EqualTo("Samo nastavno osoblje izvođenja može kreirati fasciklu."));
    }

    private static IEnumerable<object> BodiesWithoutName() =>
        [new { name = "   " }, new { name = (string?)null }, new { }];

    [TestCaseSource(nameof(BodiesWithoutName))]
    public async Task CreateFolder_BlankNullOrMissingName_Returns400UnderName(object request)
    {
        var response = await CreateAsync(TeacherId, OfferingId, request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        using var body = await ReadJsonAsync(response);
        Assert.That(body.RootElement.GetProperty("errors").GetProperty("name")[0].GetString(),
            Is.EqualTo("Naziv fascikle je obavezan."));
    }

    [Test]
    public async Task CreateFolder_NameAlreadyUsed_Returns409()
    {
        await CreateAsync(TeacherId, OfferingId, new { name = "Vežbe" });

        var response = await CreateAsync(TeacherId, OfferingId, new { name = "vežbe" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await DetailAsync(response),
            Is.EqualTo("Fascikla sa tim nazivom već postoji na ovom nivou."));
    }

    // --- US-02: opciona nadređena fascikla ---

    [Test]
    public async Task CreateFolder_WithParentFolder_Returns201AndFolderIsInsideParent()
    {
        var parentId = Guid.NewGuid();
        await AddFolderAsync(parentId, MaterialFolder.RootId, "Vežbe");

        var response = await CreateAsync(
            TeacherId, OfferingId, new { name = "Vežba 1", parentFolderId = parentId });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        using var created = await ReadJsonAsync(response);
        using var structure = await ReadJsonAsync(await GetStructureAsync(TeacherId, OfferingId));
        var root = structure.RootElement.GetProperty("folders");
        Assert.That(root.GetArrayLength(), Is.EqualTo(1));
        var subfolders = root[0].GetProperty("folders");
        Assert.That(subfolders.GetArrayLength(), Is.EqualTo(1));
        Assert.That(subfolders[0].GetProperty("id").GetGuid(),
            Is.EqualTo(created.RootElement.GetProperty("id").GetGuid()));
    }

    [Test]
    public async Task CreateFolder_RootIdAsParentFolder_CreatesFolderInRoot()
    {
        var response = await CreateAsync(
            TeacherId, OfferingId, new { name = "Vežbe", parentFolderId = MaterialFolder.RootId });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        using var structure = await ReadJsonAsync(await GetStructureAsync(TeacherId, OfferingId));
        Assert.That(structure.RootElement.GetProperty("folders")[0].GetProperty("name").GetString(),
            Is.EqualTo("Vežbe"));
    }

    // null više nije oznaka korena: koren je izostavljeno polje ili MaterialFolder.RootId.
    [TestCase("nije-guid")]
    [TestCase(null)]
    public async Task CreateFolder_MalformedOrNullParentFolderId_Returns400AndSavesNothing(string? parentFolderId)
    {
        var response = await CreateAsync(
            TeacherId, OfferingId, new { name = "Vežba 1", parentFolderId });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        using var structure = await ReadJsonAsync(await GetStructureAsync(TeacherId, OfferingId));
        Assert.That(structure.RootElement.GetProperty("folders").GetArrayLength(), Is.Zero);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task CreateFolder_ParentMissingOrFromOtherOffering_Returns404AndStructureStaysValid(
        bool parentOnOtherOffering)
    {
        var parentId = Guid.NewGuid();
        if (parentOnOtherOffering)
        {
            var folders = _factory.Services.GetRequiredService<IMaterialFolderRepository>();
            var added = await folders.AddAsync(new MaterialFolder(parentId, OtherOfferingId, MaterialFolder.RootId, "Vežbe", 0));
            Assert.That(added.IsSuccess, Is.True);
        }

        var response = await CreateAsync(
            TeacherId, OfferingId, new { name = "Vežba 1", parentFolderId = parentId });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        var structure = await GetStructureAsync(TeacherId, OfferingId);
        Assert.That(structure.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var body = await ReadJsonAsync(structure);
        Assert.That(body.RootElement.GetProperty("folders").GetArrayLength(), Is.Zero);
    }

    // --- US-04: struktura za nastavnika ---

    [Test]
    public async Task GetStructure_Staff_Returns200WithTreeAndMaterialState()
    {
        var exercisesId = Guid.NewGuid();
        await AddFolderAsync(exercisesId, MaterialFolder.RootId, "Vežbe");
        await AddFolderAsync(Guid.NewGuid(), exercisesId, "Vežba 1");
        var materials = _factory.Services.GetRequiredService<IMaterialRepository>();
        await materials.AddAsync(new Material(Guid.NewGuid(), OfferingId, "Plan rada", ""));
        await materials.AddAsync(new Material(Guid.NewGuid(), OfferingId, "Uputstvo", "", exercisesId));

        var response = await GetStructureAsync(TeacherId, OfferingId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var body = await ReadJsonAsync(response);
        var folder = body.RootElement.GetProperty("folders")[0];
        var material = body.RootElement.GetProperty("materials")[0];
        Assert.Multiple(() =>
        {
            Assert.That(folder.GetProperty("id").GetGuid(), Is.EqualTo(exercisesId));
            Assert.That(folder.GetProperty("name").GetString(), Is.EqualTo("Vežbe"));
            Assert.That(folder.GetProperty("folders")[0].GetProperty("name").GetString(), Is.EqualTo("Vežba 1"));
            Assert.That(folder.GetProperty("materials")[0].GetProperty("name").GetString(), Is.EqualTo("Uputstvo"));
            Assert.That(body.RootElement.GetProperty("materials").GetArrayLength(), Is.EqualTo(1));
            Assert.That(material.GetProperty("name").GetString(), Is.EqualTo("Plan rada"));
            Assert.That(material.GetProperty("publicationState").GetString(), Is.EqualTo("Draft"));
        });
    }

    [Test]
    public async Task GetStructure_NoFoldersAndMaterials_Returns200WithEmptyLists()
    {
        var response = await GetStructureAsync(TeacherId, OfferingId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var body = await ReadJsonAsync(response);
        Assert.That(body.RootElement.GetProperty("folders").GetArrayLength(), Is.Zero);
        Assert.That(body.RootElement.GetProperty("materials").GetArrayLength(), Is.Zero);
    }

    [Test]
    public async Task GetStructure_WithoutUser_Returns401()
    {
        var response = await GetStructureAsync(null, OfferingId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task GetStructure_UserNotStaffOfOffering_Returns403()
    {
        var response = await GetStructureAsync(TeacherId, OtherOfferingId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(await DetailAsync(response),
            Is.EqualTo("Strukturu materijala vidi samo nastavno osoblje izvođenja."));
    }

    [Test]
    public async Task GetStructure_FolderWithUnknownParent_Returns500AndNotEmptyStructure()
    {
        // Skladište odbija nepostojeću nadređenu fasciklu, pa neispravne podatke daje mock.
        var folders = new Mock<IMaterialFolderRepository>();
        folders
            .Setup(r => r.ListByOfferingAsync(OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<IReadOnlyList<MaterialFolder>>.Success(
                [new MaterialFolder(Guid.NewGuid(), OfferingId, Guid.NewGuid(), "Vežba 1", 0)]));
        _client.Dispose();
        _client = _factory
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(
                services => services.AddSingleton(folders.Object)))
            .CreateClient();

        var response = await GetStructureAsync(TeacherId, OfferingId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.InternalServerError));
        Assert.That(await DetailAsync(response), Is.EqualTo("Struktura fascikli je neispravna."));
    }
}

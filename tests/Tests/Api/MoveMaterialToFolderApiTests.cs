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
/// ST-010, US-06: HTTP ugovor za premeštanje materijala, PUT /materials/{materialId}/folder,
/// preko celog API-ja sa demo prijavom tima ST-006. Provera osoblja (ST-005) zamenjena je
/// testnim adapterom.
/// </summary>
[TestFixture]
public sealed class MoveMaterialToFolderApiTests
{
    private static readonly Guid TeacherId = Guid.Parse("7e7e7e7e-0000-0000-0000-000000000061");
    private static readonly Guid OfferingId = Guid.Parse("0ff0ff0f-0000-0000-0000-000000000061");
    private static readonly Guid OtherOfferingId = Guid.Parse("0ff0ff0f-0000-0000-0000-000000000062");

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

    private IMaterialFolderRepository Folders => _factory.Services.GetRequiredService<IMaterialFolderRepository>();

    private IMaterialRepository Materials => _factory.Services.GetRequiredService<IMaterialRepository>();

    private async Task<MaterialFolder> AddFolderAsync(string name, int sortOrder = 0, Guid? offeringId = null)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), offeringId ?? OfferingId, MaterialFolder.RootId, name, sortOrder);
        Assert.That((await Folders.AddAsync(folder)).IsSuccess, Is.True);
        return folder;
    }

    private async Task<Material> AddMaterialAsync(Guid folderId = default, Guid? offeringId = null)
    {
        var material = new Material(Guid.NewGuid(), offeringId ?? OfferingId, "Vežbe 1", "Opis", folderId);
        Assert.That((await Materials.AddAsync(material)).IsSuccess, Is.True);
        return material;
    }

    private Task<HttpResponseMessage> MoveAsync(Guid? userId, Guid materialId, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/materials/{materialId}/folder")
        {
            Content = JsonContent.Create(body)
        };
        if (userId is not null)
            request.Headers.Add(DemoAuthHandler.UserHeader, userId.Value.ToString());
        return _client.SendAsync(request);
    }

    private async Task<Guid> FolderOfAsync(Material material) =>
        (await Materials.GetByIdAsync(material.Id)).Value.FolderId;

    private static async Task<string?> DetailAsync(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("detail").GetString();
    }

    // --- Premeštanje ---

    [Test]
    public async Task Move_ToAnotherFolder_Returns204AndStructureShowsMaterialThere()
    {
        var from = await AddFolderAsync("Predavanja", 0);
        var to = await AddFolderAsync("Vežbe", 1);
        var material = await AddMaterialAsync(from.Id);

        var response = await MoveAsync(TeacherId, material.Id, new { folderId = to.Id });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        var structureRequest = new HttpRequestMessage(HttpMethod.Get, $"/offerings/{OfferingId}/material-folders");
        structureRequest.Headers.Add(DemoAuthHandler.UserHeader, TeacherId.ToString());
        var structure = await _client.SendAsync(structureRequest);
        using var body = JsonDocument.Parse(await structure.Content.ReadAsStringAsync());
        var folders = body.RootElement.GetProperty("folders").EnumerateArray().ToArray();
        var target = folders.Single(f => f.GetProperty("id").GetGuid() == to.Id);
        var source = folders.Single(f => f.GetProperty("id").GetGuid() == from.Id);
        Assert.Multiple(() =>
        {
            Assert.That(target.GetProperty("materials")[0].GetProperty("id").GetGuid(), Is.EqualTo(material.Id));
            Assert.That(source.GetProperty("materials").GetArrayLength(), Is.EqualTo(0));
        });
    }

    [Test]
    public async Task Move_WithRootId_MovesMaterialToRoot()
    {
        var from = await AddFolderAsync("Vežbe");
        var material = await AddMaterialAsync(from.Id);

        var response = await MoveAsync(TeacherId, material.Id, new { folderId = MaterialFolder.RootId });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await FolderOfAsync(material), Is.EqualTo(MaterialFolder.RootId));
    }

    // --- Odbijeni zahtevi ne menjaju fasciklu materijala ---

    // Koren se bira samo izričitim RootId; izostavljeno polje je neispravan zahtev.
    [Test]
    public async Task Move_WithoutFolderField_Returns400AndChangesNothing()
    {
        var from = await AddFolderAsync("Vežbe");
        var material = await AddMaterialAsync(from.Id);

        var response = await MoveAsync(TeacherId, material.Id, new { });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(body.RootElement.GetProperty("errors").GetProperty("folderId")[0].GetString(),
            Is.EqualTo("Odredišna fascikla nije zadata. " +
                "Za koren izvođenja pošalji 00000000-0000-0000-0000-000000000000."));
        Assert.That(await FolderOfAsync(material), Is.EqualTo(from.Id));
    }

    // null više nije oznaka korena, pa ne sme prećutno da premesti materijal.
    [Test]
    public async Task Move_WithNullFolder_Returns400AndChangesNothing()
    {
        var from = await AddFolderAsync("Vežbe");
        var material = await AddMaterialAsync(from.Id);

        var response = await MoveAsync(TeacherId, material.Id, new { folderId = (Guid?)null });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await FolderOfAsync(material), Is.EqualTo(from.Id));
    }

    [Test]
    public async Task Move_WithMisspelledFolderField_Returns400AndChangesNothing()
    {
        var from = await AddFolderAsync("Predavanja", 0);
        var to = await AddFolderAsync("Vežbe", 1);
        var material = await AddMaterialAsync(from.Id);

        var response = await MoveAsync(TeacherId, material.Id, new { folder = to.Id });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await FolderOfAsync(material), Is.EqualTo(from.Id));
    }

    [Test]
    public async Task Move_WithoutUser_Returns401AndChangesNothing()
    {
        var to = await AddFolderAsync("Vežbe");
        var material = await AddMaterialAsync();

        var response = await MoveAsync(null, material.Id, new { folderId = to.Id });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await FolderOfAsync(material), Is.EqualTo(MaterialFolder.RootId));
    }

    [Test]
    public async Task Move_UserNotStaffOfOffering_Returns403AndChangesNothing()
    {
        var from = await AddFolderAsync("Vežbe", offeringId: OtherOfferingId);
        var material = await AddMaterialAsync(from.Id, OtherOfferingId);

        var response = await MoveAsync(TeacherId, material.Id, new { folderId = MaterialFolder.RootId });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(await DetailAsync(response),
            Is.EqualTo("Samo nastavno osoblje izvođenja može premestiti materijal."));
        Assert.That(await FolderOfAsync(material), Is.EqualTo(from.Id));
    }

    [Test]
    public async Task Move_RandomUser_Returns403AndChangesNothing()
    {
        var to = await AddFolderAsync("Vežbe");
        var material = await AddMaterialAsync();

        var response = await MoveAsync(Guid.NewGuid(), material.Id, new { folderId = to.Id });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(await FolderOfAsync(material), Is.EqualTo(MaterialFolder.RootId));
    }

    [Test]
    public async Task Move_UnknownMaterial_Returns404()
    {
        var to = await AddFolderAsync("Vežbe");

        var response = await MoveAsync(TeacherId, Guid.NewGuid(), new { folderId = to.Id });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Move_UnknownFolder_Returns404AndChangesNothing()
    {
        var from = await AddFolderAsync("Vežbe");
        var material = await AddMaterialAsync(from.Id);

        var response = await MoveAsync(TeacherId, material.Id, new { folderId = Guid.NewGuid() });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await FolderOfAsync(material), Is.EqualTo(from.Id));
    }

    // Drugi nastavnik povlači materijal dok je premeštanje u obradi (posle učitavanja, pre čuvanja).
    // Premeštanje se odbija, pa materijal ne postaje ponovo objavljen.
    [Test]
    public async Task Move_MaterialWithdrawnMeanwhile_Returns409AndMaterialStaysWithdrawn()
    {
        var staffChecker = new Mock<IOfferingStaffChecker>();
        await using var factory = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton(staffChecker.Object)));
        using var client = factory.CreateClient();
        var materials = factory.Services.GetRequiredService<IMaterialRepository>();
        var folderId = Guid.NewGuid();
        var folders = factory.Services.GetRequiredService<IMaterialFolderRepository>();
        await folders.AddAsync(new MaterialFolder(folderId, OfferingId, MaterialFolder.RootId, "Predavanja", 0));
        var material = new Material(Guid.NewGuid(), OfferingId, "Vežbe 1", "Opis", folderId);
        material.Publish();
        await materials.AddAsync(material);
        staffChecker
            .Setup(s => s.IsStaffOnOfferingAsync(TeacherId, OfferingId, It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                var withdrawn = (await materials.GetByIdAsync(material.Id)).Value;
                withdrawn.Withdraw();
                return (await materials.UpdateAsync(withdrawn)).IsSuccess;
            });

        var request = new HttpRequestMessage(HttpMethod.Put, $"/materials/{material.Id}/folder")
        {
            Content = JsonContent.Create(new { folderId = MaterialFolder.RootId })
        };
        request.Headers.Add(DemoAuthHandler.UserHeader, TeacherId.ToString());
        var response = await client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await DetailAsync(response),
            Is.EqualTo("Materijal je u međuvremenu izmenjen. Učitajte ga ponovo, pa ponovite izmenu."));
        var stored = (await materials.GetByIdAsync(material.Id)).Value;
        Assert.Multiple(() =>
        {
            Assert.That(stored.PublicationState, Is.EqualTo(MaterialPublicationState.Withdrawn));
            Assert.That(stored.FolderId, Is.EqualTo(folderId));
        });
    }

    // US-06, druga stavka: fascikla drugog izvođenja se odbija istim odgovorom kao nepostojeća,
    // pa direktan API poziv ne otkriva da tuđa fascikla postoji.
    [Test]
    public async Task Move_ToFolderOfAnotherOffering_Returns404AndChangesNothing()
    {
        var from = await AddFolderAsync("Predavanja");
        var foreign = await AddFolderAsync("Vežbe", offeringId: OtherOfferingId);
        var material = await AddMaterialAsync(from.Id);

        var response = await MoveAsync(TeacherId, material.Id, new { folderId = foreign.Id });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await FolderOfAsync(material), Is.EqualTo(from.Id));
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Authentication;
using Application.Engagements;
using Application.Materials;
using Domain.Materials;
using Infrastructure.Demo;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// ST-010, US-07: strukturu izvođenja menja samo angažovano nastavno osoblje. Provera osoblja
/// se ne zamenjuje testnim adapterom, pa testovi pokrivaju i njenu registraciju u API-ju;
/// iz memorije su samo početna angažovanja, da test ne zavisi od JSON fajla.
/// </summary>
[TestFixture]
public sealed class MaterialFolderStaffAccessApiTests
{
    private static readonly Guid ErsOfferingId = DemoActivities.ErsOfferingId;
    private static readonly Guid OibOfferingId = Guid.Parse("33333333-0000-0000-0000-000000000002");

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddSingleton<IStaffOfferingsReader>(DemoData.CreateStaffOfferingsReader())));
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

    private async Task<MaterialFolder> AddFolderAsync(string name)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), ErsOfferingId, MaterialFolder.RootId, name, 0);
        Assert.That((await Folders.AddAsync(folder)).IsSuccess, Is.True);
        return folder;
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, Guid userId, object body)
    {
        var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        request.Headers.Add(DemoAuthHandler.UserHeader, userId.ToString());
        return _client.SendAsync(request);
    }

    private Task<HttpResponseMessage> CreateAsync(Guid userId, Guid offeringId) =>
        SendAsync(HttpMethod.Post, $"/offerings/{offeringId}/material-folders", userId, new { name = "Vežbe" });

    // --- Angažovano osoblje ---

    [Test]
    public async Task EngagedTeacher_CreatesFolder()
    {
        var response = await CreateAsync(DemoData.DemoTeacherId, ErsOfferingId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }

    [Test]
    public async Task EngagedTeacher_RenamesFolder()
    {
        var folder = await AddFolderAsync("Vežbe");

        var response = await SendAsync(
            HttpMethod.Put, $"/material-folders/{folder.Id}/name", DemoData.DemoTeacherId, new { name = "Ispiti" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await Folders.GetByIdAsync(folder.Id)).Value.Name, Is.EqualTo("Ispiti"));
    }

    [Test]
    public async Task EngagedTeacher_MovesMaterial()
    {
        var folder = await AddFolderAsync("Vežbe");
        var material = new Material(Guid.NewGuid(), ErsOfferingId, "Skripta", "", MaterialFolder.RootId);
        Assert.That((await Materials.AddAsync(material)).IsSuccess, Is.True);

        var response = await SendAsync(
            HttpMethod.Put, $"/materials/{material.Id}/folder", DemoData.DemoTeacherId, new { folderId = folder.Id });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That((await Materials.GetByIdAsync(material.Id)).Value.FolderId, Is.EqualTo(folder.Id));
    }

    [Test]
    public async Task EngagedTeacher_RemovesFolder()
    {
        var folder = await AddFolderAsync("Vežbe");

        var response = await SendAsync(
            HttpMethod.Delete, $"/material-folders/{folder.Id}", DemoData.DemoTeacherId, new { });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That((await Folders.GetByIdAsync(folder.Id)).IsFailure, Is.True);
    }

    // --- Ista asistentkinja: angažovana na OIB, uklonjena sa ERS ---

    [Test]
    public async Task EngagedAssistant_CreatesFolder()
    {
        var response = await CreateAsync(DemoData.DemoAssistantId, OibOfferingId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }

    [Test]
    public async Task RemovedAssistant_Returns403WithReasonAndCreatesNothing()
    {
        var response = await CreateAsync(DemoData.DemoAssistantId, ErsOfferingId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(body.RootElement.GetProperty("detail").GetString(),
            Is.EqualTo("Samo nastavno osoblje izvođenja može kreirati fasciklu."));
        Assert.That((await Folders.ListByParentAsync(ErsOfferingId, MaterialFolder.RootId)).Value, Is.Empty);
    }
}

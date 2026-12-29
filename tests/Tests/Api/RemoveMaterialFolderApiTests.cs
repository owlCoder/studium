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
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// ST-010, US-10: HTTP ugovor za uklanjanje fascikle, DELETE /material-folders/{folderId},
/// preko celog API-ja sa demo prijavom tima ST-006. Provera osoblja (ST-005) zamenjena je
/// testnim adapterom.
/// </summary>
[TestFixture]
public sealed class RemoveMaterialFolderApiTests
{
    private static readonly Guid TeacherId = Guid.Parse("7e7e7e7e-0000-0000-0000-000000000021");
    private static readonly Guid OfferingId = Guid.Parse("0ff0ff0f-0000-0000-0000-000000000021");
    private static readonly Guid OtherOfferingId = Guid.Parse("0ff0ff0f-0000-0000-0000-000000000022");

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

    private async Task<MaterialFolder> AddFolderAsync(string name, int sortOrder = 0, Guid? offeringId = null, Guid parentId = default)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), offeringId ?? OfferingId, parentId, name, sortOrder);
        Assert.That((await Folders.AddAsync(folder)).IsSuccess, Is.True);
        return folder;
    }

    private async Task<Material> AddMaterialAsync(Guid folderId)
    {
        var material = new Material(Guid.NewGuid(), OfferingId, "Skripta", "", folderId);
        var materials = _factory.Services.GetRequiredService<IMaterialRepository>();
        Assert.That((await materials.AddAsync(material)).IsSuccess, Is.True);
        return material;
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, Guid? userId, object? body = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        if (userId is not null)
            request.Headers.Add(DemoAuthHandler.UserHeader, userId.Value.ToString());
        return _client.SendAsync(request);
    }

    private Task<HttpResponseMessage> RemoveAsync(Guid? userId, Guid folderId) =>
        SendAsync(HttpMethod.Delete, $"/material-folders/{folderId}", userId);

    private async Task<bool> ExistsAsync(MaterialFolder folder) =>
        (await Folders.GetByIdAsync(folder.Id)).IsSuccess;

    [Test]
    public async Task Remove_Staff_Returns204AndFolderIsNoLongerInStructure()
    {
        var kept = await AddFolderAsync("Predavanja", 0);
        var removed = await AddFolderAsync("Vežbe", 1);

        var response = await RemoveAsync(TeacherId, removed.Id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var structure = await SendAsync(HttpMethod.Get, $"/offerings/{OfferingId}/material-folders", TeacherId);
        Assert.That(structure.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var body = JsonDocument.Parse(await structure.Content.ReadAsStringAsync());
        var ids = body.RootElement.GetProperty("folders").EnumerateArray()
            .Select(f => f.GetProperty("id").GetGuid());
        Assert.That(ids, Is.EqualTo(new[] { kept.Id }));
    }

    private static async Task AssertNotEmptyConflictAsync(HttpResponseMessage response)
    {
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(body.RootElement.GetProperty("detail").GetString(),
            Is.EqualTo("Fascikla nije prazna. Prvo premestite materijale i uklonite podfascikle."));
    }

    // Vraća jedinu fasciklu u korenu; struktura posle odbijanja mora ostati ispravna (200).
    private async Task<JsonElement> GetSingleRootFolderAsync()
    {
        var response = await SendAsync(HttpMethod.Get, $"/offerings/{OfferingId}/material-folders", TeacherId);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("folders").EnumerateArray().Single().Clone();
    }

    [Test]
    public async Task Remove_FolderWithSubfolder_Returns409AndStructureStaysSame()
    {
        var parent = await AddFolderAsync("Vežbe");
        var child = await AddFolderAsync("Vežba 1", parentId: parent.Id);

        var response = await RemoveAsync(TeacherId, parent.Id);

        await AssertNotEmptyConflictAsync(response);
        var root = await GetSingleRootFolderAsync();
        Assert.That(root.GetProperty("id").GetGuid(), Is.EqualTo(parent.Id));
        Assert.That(root.GetProperty("folders").EnumerateArray().Single().GetProperty("id").GetGuid(), Is.EqualTo(child.Id));
    }

    [Test]
    public async Task Remove_FolderWithMaterial_Returns409UntilMaterialIsMoved()
    {
        var folder = await AddFolderAsync("Vežbe");
        var material = await AddMaterialAsync(folder.Id);

        var rejected = await RemoveAsync(TeacherId, folder.Id);

        await AssertNotEmptyConflictAsync(rejected);
        var root = await GetSingleRootFolderAsync();
        Assert.That(root.GetProperty("materials").EnumerateArray().Single().GetProperty("id").GetGuid(), Is.EqualTo(material.Id));

        var moved = await SendAsync(
            HttpMethod.Put, $"/materials/{material.Id}/folder", TeacherId, new { folderId = MaterialFolder.RootId });
        Assert.That(moved.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        var removed = await RemoveAsync(TeacherId, folder.Id);

        Assert.That(removed.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await ExistsAsync(folder), Is.False);
    }

    [Test]
    public async Task Remove_WithoutUser_Returns401AndChangesNothing()
    {
        var folder = await AddFolderAsync("Vežbe");

        var response = await RemoveAsync(null, folder.Id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await ExistsAsync(folder), Is.True);
    }

    [Test]
    public async Task Remove_StaffOfAnotherOffering_Returns403AndChangesNothing()
    {
        var folder = await AddFolderAsync("Vežbe", offeringId: OtherOfferingId);

        var response = await RemoveAsync(TeacherId, folder.Id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(body.RootElement.GetProperty("detail").GetString(),
            Is.EqualTo("Samo nastavno osoblje izvođenja može ukloniti fasciklu."));
        Assert.That(await ExistsAsync(folder), Is.True);
    }

    [Test]
    public async Task Remove_RandomUser_Returns403AndChangesNothing()
    {
        var folder = await AddFolderAsync("Vežbe");

        var response = await RemoveAsync(Guid.NewGuid(), folder.Id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(await ExistsAsync(folder), Is.True);
    }

    [Test]
    public async Task Remove_UnknownFolder_Returns404()
    {
        var response = await RemoveAsync(TeacherId, Guid.NewGuid());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Remove_SameFolderTwice_SecondReturns404()
    {
        var folder = await AddFolderAsync("Vežbe");
        await RemoveAsync(TeacherId, folder.Id);

        var response = await RemoveAsync(TeacherId, folder.Id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}

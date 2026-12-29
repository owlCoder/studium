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
/// ST-010, preimenovanje foldera: HTTP ugovor za preimenovanje fascikle, PUT /material-folders/{folderId}/name,
/// preko celog API-ja sa demo prijavom tima ST-006. Provera osoblja (ST-005) zamenjena je
/// testnim adapterom.
/// </summary>
[TestFixture]
public sealed class RenameMaterialFolderApiTests
{
    private static readonly Guid TeacherId = Guid.Parse("7e7e7e7e-0000-0000-0000-000000000011");
    private static readonly Guid OfferingId = Guid.Parse("0ff0ff0f-0000-0000-0000-000000000011");
    private static readonly Guid OtherOfferingId = Guid.Parse("0ff0ff0f-0000-0000-0000-000000000012");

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

    private async Task<MaterialFolder> AddFolderAsync(
        string name, int sortOrder = 0, Guid? offeringId = null, Guid parentId = default)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), offeringId ?? OfferingId, parentId, name, sortOrder);
        Assert.That((await Folders.AddAsync(folder)).IsSuccess, Is.True);
        return folder;
    }

    private Task<HttpResponseMessage> RenameAsync(Guid? userId, Guid folderId, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/material-folders/{folderId}/name")
        {
            Content = JsonContent.Create(body)
        };
        if (userId is not null)
            request.Headers.Add(DemoAuthHandler.UserHeader, userId.Value.ToString());
        return _client.SendAsync(request);
    }

    private async Task<string> NameOfAsync(MaterialFolder folder) =>
        (await Folders.GetByIdAsync(folder.Id)).Value.Name;

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync());

    private static async Task<string> DetailAsync(HttpResponseMessage response)
    {
        using var body = await ReadJsonAsync(response);
        return body.RootElement.GetProperty("detail").GetString() ?? string.Empty;
    }

    [Test]
    public async Task Rename_Staff_Returns200WithSameIdAndPosition()
    {
        await AddFolderAsync("Predavanja", 0);
        var folder = await AddFolderAsync("Vežbe", 1);

        var response = await RenameAsync(TeacherId, folder.Id, new { name = " Laboratorija " });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var body = await ReadJsonAsync(response);
        Assert.Multiple(async () =>
        {
            Assert.That(body.RootElement.GetProperty("id").GetGuid(), Is.EqualTo(folder.Id));
            Assert.That(body.RootElement.GetProperty("name").GetString(), Is.EqualTo("Laboratorija"));
            Assert.That(body.RootElement.GetProperty("sortOrder").GetInt32(), Is.EqualTo(1));
            Assert.That(await NameOfAsync(folder), Is.EqualTo("Laboratorija"));
        });
    }

    [Test]
    public async Task Rename_Staff_KeepsSubfolderInsideRenamedFolder()
    {
        var parent = await AddFolderAsync("Vežbe");
        var child = await AddFolderAsync("Vežba 1", parentId: parent.Id);

        await RenameAsync(TeacherId, parent.Id, new { name = "Laboratorija" });

        var children = (await Folders.ListByParentAsync(OfferingId, parent.Id)).Value;
        Assert.That(children.Select(f => f.Id), Is.EqualTo(new[] { child.Id }));
    }

    [Test]
    public async Task Rename_WithoutUser_Returns401AndChangesNothing()
    {
        var folder = await AddFolderAsync("Vežbe");

        var response = await RenameAsync(null, folder.Id, new { name = "Ispiti" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await NameOfAsync(folder), Is.EqualTo("Vežbe"));
    }

    [Test]
    public async Task Rename_UserNotStaffOfOffering_Returns403AndChangesNothing()
    {
        var folder = await AddFolderAsync("Vežbe", offeringId: OtherOfferingId);

        var response = await RenameAsync(TeacherId, folder.Id, new { name = "Ispiti" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(await DetailAsync(response),
            Is.EqualTo("Samo nastavno osoblje izvođenja može preimenovati fasciklu."));
        Assert.That(await NameOfAsync(folder), Is.EqualTo("Vežbe"));
    }

    [Test]
    public async Task Rename_RandomUser_Returns403()
    {
        var folder = await AddFolderAsync("Vežbe");

        var response = await RenameAsync(Guid.NewGuid(), folder.Id, new { name = "Ispiti" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Rename_UnknownFolder_Returns404()
    {
        var response = await RenameAsync(TeacherId, Guid.NewGuid(), new { name = "Ispiti" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    private static IEnumerable<object> BodiesWithoutName() =>
        [new { name = "   " }, new { name = (string?)null }, new { }];

    [TestCaseSource(nameof(BodiesWithoutName))]
    public async Task Rename_BlankNullOrMissingName_Returns400UnderName(object request)
    {
        var folder = await AddFolderAsync("Vežbe");

        var response = await RenameAsync(TeacherId, folder.Id, request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        using var body = await ReadJsonAsync(response);
        Assert.That(body.RootElement.GetProperty("errors").GetProperty("name")[0].GetString(),
            Is.EqualTo("Naziv fascikle je obavezan."));
        Assert.That(await NameOfAsync(folder), Is.EqualTo("Vežbe"));
    }

    [Test]
    public async Task Rename_NameUsedByAnotherFolderOnSameLevel_Returns409()
    {
        await AddFolderAsync("Predavanja", 0);
        var folder = await AddFolderAsync("Vežbe", 1);

        var response = await RenameAsync(TeacherId, folder.Id, new { name = "predavanja" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await DetailAsync(response),
            Is.EqualTo("Fascikla sa tim nazivom već postoji na ovom nivou."));
        Assert.That(await NameOfAsync(folder), Is.EqualTo("Vežbe"));
    }

    [Test]
    public async Task Rename_SameName_Returns200()
    {
        var folder = await AddFolderAsync("Vežbe");

        var response = await RenameAsync(TeacherId, folder.Id, new { name = "Vežbe" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}

using System.Net;
using System.Text;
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
/// ST-010, US-08: HTTP ugovor za PUT /material-folders/{folderId}/parent.
/// Provera osoblja (ST-005) zamenjena je testnim adapterom.
/// </summary>
[TestFixture]
public sealed class MoveMaterialFolderApiTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid OtherOfferingId = Guid.NewGuid();

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private MaterialFolder _lectures = null!;
    private MaterialFolder _exercises = null!;
    private MaterialFolder _exercise1 = null!;
    private MaterialFolder _foreign = null!;
    private Material _material = null!;

    // Koren: Predavanja, Vežbe > Vežba 1 > materijal Zadaci.
    [SetUp]
    public async Task SetUp()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddSingleton<IOfferingStaffChecker>(
                    new InMemoryOfferingStaffChecker([(TeacherId, OfferingId), (TeacherId, OtherOfferingId)]))));
        _client = _factory.CreateClient();

        _lectures = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Predavanja", 0);
        _exercises = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 1);
        _exercise1 = new MaterialFolder(Guid.NewGuid(), OfferingId, _exercises.Id, "Vežba 1", 0);
        _foreign = new MaterialFolder(Guid.NewGuid(), OtherOfferingId, MaterialFolder.RootId, "Tuđa", 0);
        _material = new Material(Guid.NewGuid(), OfferingId, "Zadaci", string.Empty, _exercise1.Id);

        var folders = _factory.Services.GetRequiredService<IMaterialFolderRepository>();
        foreach (var folder in new[] { _lectures, _exercises, _exercise1, _foreign })
            await folders.AddAsync(folder);
        await _factory.Services.GetRequiredService<IMaterialRepository>().AddAsync(_material);
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static HttpRequestMessage MoveRequest(Guid folderId, string json) =>
        new(HttpMethod.Put, $"/material-folders/{folderId}/parent")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, Guid userId)
    {
        request.Headers.Add(DemoAuthHandler.UserHeader, userId.ToString());
        return _client.SendAsync(request);
    }

    private Task<HttpResponseMessage> MoveAsync(Guid folderId, Guid parentId) =>
        SendAsync(MoveRequest(folderId, $$"""{"parentFolderId":"{{parentId}}"}"""), TeacherId);

    // Struktura se čita kroz API (US-04), kao što bi je video nastavnik.
    private async Task<string> StructureAsync()
    {
        var response = await SendAsync(
            new HttpRequestMessage(HttpMethod.Get, $"/offerings/{OfferingId}/material-folders"), TeacherId);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        return await response.Content.ReadAsStringAsync();
    }

    private static async Task<string?> DetailAsync(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("detail").GetString();
    }

    [Test]
    public async Task Move_Staff_Returns204AndContentGoesWithFolder()
    {
        var response = await MoveAsync(_exercise1.Id, _lectures.Id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        using var structure = JsonDocument.Parse(await StructureAsync());
        var lectures = structure.RootElement.GetProperty("folders").EnumerateArray()
            .Single(f => f.GetProperty("id").GetGuid() == _lectures.Id);
        var moved = lectures.GetProperty("folders").EnumerateArray().Single();
        Assert.That(moved.GetProperty("id").GetGuid(), Is.EqualTo(_exercise1.Id));
        Assert.That(
            moved.GetProperty("materials").EnumerateArray().Single().GetProperty("id").GetGuid(),
            Is.EqualTo(_material.Id));
    }

    [Test]
    public async Task Move_ToRoot_Returns204AndFolderIsLastInRoot()
    {
        var response = await MoveAsync(_exercise1.Id, MaterialFolder.RootId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        using var structure = JsonDocument.Parse(await StructureAsync());
        Assert.That(
            structure.RootElement.GetProperty("folders").EnumerateArray().Select(f => f.GetProperty("id").GetGuid()),
            Is.EqualTo(new[] { _lectures.Id, _exercises.Id, _exercise1.Id }));
    }

    // Poslovni scenario, korak 8: „Vežbe” u „Vežba 1”, i fascikla u samu sebe.
    [TestCase(true)]
    [TestCase(false)]
    public async Task Move_IntoOwnSubfolderOrItself_Returns409WithReason(bool intoSubfolder)
    {
        var before = await StructureAsync();

        var response = await MoveAsync(_exercises.Id, intoSubfolder ? _exercise1.Id : _exercises.Id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await DetailAsync(response),
            Is.EqualTo("Fascikla ne može da se premesti u samu sebe ni u svoju podfasciklu."));
        Assert.That(await StructureAsync(), Is.EqualTo(before));
    }

    [Test]
    public async Task Move_NameTakenOnNewLevel_Returns409WithReason()
    {
        await _factory.Services.GetRequiredService<IMaterialFolderRepository>().AddAsync(
            new MaterialFolder(Guid.NewGuid(), OfferingId, _lectures.Id, "Vežba 1", 0));
        var before = await StructureAsync();

        var response = await MoveAsync(_exercise1.Id, _lectures.Id);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await DetailAsync(response), Is.EqualTo("Fascikla sa tim nazivom već postoji na ovom nivou."));
        Assert.That(await StructureAsync(), Is.EqualTo(before));
    }

    // Tuđa fascikla daje isti odgovor kao nepostojeća.
    [Test]
    public async Task Move_UnknownFolderOrTargetOrForeignTarget_Returns404()
    {
        var before = await StructureAsync();

        var responses = new[]
        {
            await MoveAsync(Guid.NewGuid(), _lectures.Id),
            await MoveAsync(_exercise1.Id, Guid.NewGuid()),
            await MoveAsync(_exercise1.Id, _foreign.Id)
        };

        Assert.That(responses.Select(r => r.StatusCode), Is.All.EqualTo(HttpStatusCode.NotFound));
        Assert.That(await StructureAsync(), Is.EqualTo(before));
    }

    // Bez izričitog odredišta fascikla ne sme prećutno da ode u koren.
    [TestCase("{}")]
    [TestCase("""{"folderId":"00000000-0000-0000-0000-000000000000"}""")]
    [TestCase("""{"parentFolderId":null}""")]
    [TestCase("""{"parentFolderId":"nije-guid"}""")]
    public async Task Move_WithoutValidTarget_Returns400AndChangesNothing(string json)
    {
        var before = await StructureAsync();

        var response = await SendAsync(MoveRequest(_exercise1.Id, json), TeacherId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await StructureAsync(), Is.EqualTo(before));
    }

    [Test]
    public async Task Move_UserNotStaff_Returns403WithReasonAndChangesNothing()
    {
        var before = await StructureAsync();

        var response = await SendAsync(
            MoveRequest(_exercise1.Id, $$"""{"parentFolderId":"{{_lectures.Id}}"}"""), Guid.NewGuid());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(await DetailAsync(response),
            Is.EqualTo("Samo nastavno osoblje izvođenja može premestiti fasciklu."));
        Assert.That(await StructureAsync(), Is.EqualTo(before));
    }

    [Test]
    public async Task Move_WithoutUser_Returns401()
    {
        var response = await _client.SendAsync(
            MoveRequest(_exercise1.Id, $$"""{"parentFolderId":"{{_lectures.Id}}"}"""));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
}

using System.Net;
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
/// ST-010, US-09: HTTP ugovor za POST /material-folders/{folderId}/move-up i /move-down.
/// Provera osoblja (ST-005) zamenjena je testnim adapterom.
/// </summary>
[TestFixture]
public sealed class ReorderMaterialFolderApiTests
{
    private static readonly Guid TeacherId = Guid.Parse("7e7e7e7e-0000-0000-0000-000000000031");
    private static readonly Guid OfferingId = Guid.Parse("0ff0ff0f-0000-0000-0000-000000000031");

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private MaterialFolder _first = null!;
    private MaterialFolder _second = null!;

    [SetUp]
    public async Task SetUp()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddSingleton<IOfferingStaffChecker>(
                    new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]))));
        _client = _factory.CreateClient();

        _first = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Predavanja", 0);
        _second = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 1);
        var folders = _factory.Services.GetRequiredService<IMaterialFolderRepository>();
        await folders.AddAsync(_first);
        await folders.AddAsync(_second);
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, Guid userId)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add(DemoAuthHandler.UserHeader, userId.ToString());
        return _client.SendAsync(request);
    }

    // Redosled se čita kroz strukturu (US-04), kao što bi ga video nastavnik.
    private async Task<Guid[]> OrderAsync()
    {
        var response = await SendAsync(HttpMethod.Get, $"/offerings/{OfferingId}/material-folders", TeacherId);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("folders").EnumerateArray()
            .Select(f => f.GetProperty("id").GetGuid())
            .ToArray();
    }

    [Test]
    public async Task MoveUpThenDown_Staff_Returns204AndChangesStructureOrder()
    {
        var up = await SendAsync(HttpMethod.Post, $"/material-folders/{_second.Id}/move-up", TeacherId);
        Assert.That(up.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await OrderAsync(), Is.EqualTo(new[] { _second.Id, _first.Id }));

        var down = await SendAsync(HttpMethod.Post, $"/material-folders/{_second.Id}/move-down", TeacherId);
        Assert.That(down.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await OrderAsync(), Is.EqualTo(new[] { _first.Id, _second.Id }));
    }

    [Test]
    public async Task MoveUp_FirstFolder_Returns409WithReason()
    {
        var response = await SendAsync(HttpMethod.Post, $"/material-folders/{_first.Id}/move-up", TeacherId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(body.RootElement.GetProperty("detail").GetString(),
            Is.EqualTo("Fascikla je već prva na svom nivou."));
    }

    [Test]
    public async Task MoveUp_UserNotStaff_Returns403AndChangesNothing()
    {
        var response = await SendAsync(HttpMethod.Post, $"/material-folders/{_second.Id}/move-up", Guid.NewGuid());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(await OrderAsync(), Is.EqualTo(new[] { _first.Id, _second.Id }));
    }

    [Test]
    public async Task MoveUp_UnknownFolder_Returns404()
    {
        var response = await SendAsync(HttpMethod.Post, $"/material-folders/{Guid.NewGuid()}/move-up", TeacherId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task MoveUp_WithoutUser_Returns401()
    {
        var response = await _client.SendAsync(
            new HttpRequestMessage(HttpMethod.Post, $"/material-folders/{_second.Id}/move-up"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Authentication;
using Application.Materials;
using Infrastructure.Materials;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// ST-010, US-01: HTTP ugovor za kreiranje fascikle u korenu izvođenja, preko celog API-ja sa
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

    [TestCase(true)]
    [TestCase(false)]
    public async Task CreateFolder_BlankOrMissingName_Returns400UnderName(bool sendName)
    {
        object request = sendName ? new { name = "   " } : new { };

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
}

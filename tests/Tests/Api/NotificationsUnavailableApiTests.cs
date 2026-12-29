using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// ST-017, sprint 3 US-03 (zahtev 4.3): kada fajl sa obaveštenjima ne može da se pročita,
/// GET /api/notifications vraća 503 sa porukom, a ne praznu listu; fajl ostaje netaknut.
/// </summary>
[TestFixture]
public sealed class NotificationsUnavailableApiTests
{
    private const string CorruptContent = "{ ovo nije json";

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private string _file = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _file = Path.Combine(Path.GetTempPath(), $"obavestenja-{Guid.NewGuid():N}.json");
        File.WriteAllText(_file, CorruptContent);
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("Notifications:JsonFilePath", _file));
        _client = _factory.CreateClient();
        _client.DefaultRequestHeaders.Add(DemoAuthHandler.UserHeader, Guid.NewGuid().ToString());
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
        File.Delete(_file);
    }

    [Test]
    public async Task Get_CorruptStore_Returns503WithMessage()
    {
        // Act
        var response = await _client.GetAsync("/api/notifications");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
            Assert.That(body.GetProperty("message").GetString(),
                Is.EqualTo("Obaveštenja trenutno nisu dostupna. Pokušajte ponovo kasnije."));
            Assert.That(File.ReadAllText(_file), Is.EqualTo(CorruptContent));
        });
    }
}

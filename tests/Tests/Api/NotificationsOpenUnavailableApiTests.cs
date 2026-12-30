using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// ST-017, sprint 3 US-04: kada fajl sa obaveštenjima ne može da se pročita, označavanje
/// i otvaranje vraćaju 503 sa porukom, a ne 404 "nije pronađeno"; fajl ostaje netaknut.
/// </summary>
[TestFixture]
public sealed class NotificationsOpenUnavailableApiTests
{
    private const string CorruptContent = "{ ovo nije json";
    private const string Message = "Obaveštenja trenutno nisu dostupna. Pokušajte ponovo kasnije.";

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

    [TestCase("read")]
    [TestCase("open")]
    public async Task Post_CorruptStore_Returns503WithMessage(string action)
    {
        // Act
        var response = await _client.PostAsync($"/api/notifications/{Guid.NewGuid()}/{action}", null);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
            Assert.That(body.GetProperty("message").GetString(), Is.EqualTo(Message));
            Assert.That(File.ReadAllText(_file), Is.EqualTo(CorruptContent));
        });
    }
}

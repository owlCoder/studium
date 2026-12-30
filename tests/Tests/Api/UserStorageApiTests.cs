using System.Net;
using System.Net.Http.Json;
using Application.Users;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>ST-002: nalog kreiran kroz API ostaje i posle ponovnog pokretanja aplikacije.</summary>
[TestFixture]
public sealed class UserStorageApiTests
{
    private string _folder = string.Empty;

    [SetUp]
    public void SetUp() =>
        _folder = Path.Combine(Path.GetTempPath(), "studium-korisnici-api-" + Guid.NewGuid().ToString("N"));

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private WebApplicationFactory<Program> StartApp() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Testing")
            .UseSetting("Users:JsonFilePath", Path.Combine(_folder, "korisnici.json")));

    private static async Task<HttpStatusCode> Register(WebApplicationFactory<Program> app, string username)
    {
        using var client = app.CreateClient();
        using var response = await client.PostAsJsonAsync("/users",
            new { FirstName = "Marko", LastName = "Marković", Username = username, Role = 3 });
        return response.StatusCode;
    }

    [Test]
    public async Task RegisteredUser_IsKept_AfterRestart()
    {
        await using (var app = StartApp())
        {
            Assert.That(await Register(app, "marko.test"),
                Is.EqualTo(HttpStatusCode.Created));
        }

        await using var restarted = StartApp();

        var user = await restarted.Services
            .GetRequiredService<IUserRepository>()
            .GetByUsernameAsync("marko.test");

        Assert.That(user?.LastName, Is.EqualTo("Marković"));

        Assert.That(await Register(restarted, "MARKO.TEST"),
            Is.EqualTo(HttpStatusCode.Conflict));
    }
}

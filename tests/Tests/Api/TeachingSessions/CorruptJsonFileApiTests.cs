using Application.TeachingSessions;
using System.Net;
using System.Net.Http.Headers;
using Api.TeachingSessions;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Oštećen JSON fajl termina (ST-031, ADR-0006): aplikacija radi dalje, zahtevi za
/// termine dobijaju 503 sa porukom, fajl se ne prepisuje, a kada se popravi,
/// sledeći zahtev radi bez ponovnog pokretanja.
/// </summary>
[TestFixture]
public sealed class CorruptJsonFileApiTests
{
    private const string Corrupt = "{ ovo nije json";

    private string _directory = null!;
    private string _sessionsFile = null!;
    private WebApplicationFactory<Program> _app = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(Path.GetTempPath(), "studium-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _sessionsFile = Path.Combine(_directory, TeachingServiceCollectionExtensions.SessionsFileName);
        File.WriteAllText(_sessionsFile, Corrupt);

        _app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Testing")
            .UseSetting("TeachingSessions:JsonDataDirectory", _directory)
            .ConfigureTestServices(services =>
                services.AddSingleton<ITeachingStaffAccess>(FakeTeachingStaffAccess.AllowEveryone())));

        var token = "test-" + Guid.NewGuid().ToString("N");
        var teacher = Guid.NewGuid();
        _app.Services.GetRequiredService<InMemorySessionReader>().Register(token, teacher);
        _app.Services.GetRequiredService<InMemoryAccountStatusReader>().Activate(teacher);
        _client = _app.CreateClient();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _app.Dispose();
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Test]
    public async Task CorruptFile_IsServiceUnavailable_AndFileIsNotOverwritten()
    {
        var day = await _client.GetAsync($"/offerings/{Guid.NewGuid()}/sessions?date=2026-11-07");
        var held = await _client.PostAsync($"/sessions/{Guid.NewGuid()}/held", null);

        Assert.That(day.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
        Assert.That(await TeachingApi.DetailOf(day), Is.EqualTo(StorageFailureFilter.Message));
        Assert.That(held.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
        Assert.That(File.ReadAllText(_sessionsFile), Is.EqualTo(Corrupt));
    }

    [Test]
    public async Task OtherEndpoints_KeepWorking()
    {
        var health = await _client.GetAsync("/health");

        Assert.That(health.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task FixedFile_IsReadOnNextRequest_WithoutRestart()
    {
        await _client.GetAsync($"/offerings/{Guid.NewGuid()}/sessions?date=2026-11-07");
        File.WriteAllText(_sessionsFile, "[]");

        var day = await _client.GetAsync($"/offerings/{Guid.NewGuid()}/sessions?date=2026-11-07");

        Assert.That(day.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}

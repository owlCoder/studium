using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Api.TeachingSessions;
using Infrastructure.Demo;
using Infrastructure.Identity;
using Infrastructure.TeachingSessions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Prava provera pristupa sa demo angažovanjima (US-7.2), bez zamene u testu:
/// demo nastavnik je odgovorni nastavnik na ERS 2026/27 i unosi termin, a demo
/// asistentkinja je uklonjena sa ERS-a i demo student nije osoblje, pa dobijaju 403.
/// </summary>
[TestFixture]
public sealed class TeachingAccessDemoApiTests
{
    private static readonly DateTime Start = new(2026, 11, 7, 10, 0, 0);

    private WebApplicationFactory<Program> _app = null!;

    [SetUp]
    public void SetUp() =>
        _app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Testing")
            .UseSetting("TeachingSessions:SeedDemoData", "true"));

    [TearDown]
    public void TearDown() => _app.Dispose();

    private HttpClient SignedInAs(Guid userId)
    {
        var token = "test-" + Guid.NewGuid().ToString("N");
        _app.Services.GetRequiredService<InMemorySessionReader>().Register(token, userId);
        _app.Services.GetRequiredService<InMemoryAccountStatusReader>().Activate(userId);
        var client = _app.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static Task<HttpResponseMessage> CreateOnErsAsync(HttpClient client) =>
        client.PostAsJsonAsync("/sessions", new CreateSessionRequest(
            "Vežbe", TeachingDemoData.ErsOfferingId, TeachingDemoData.GroupV1,
            Start, Start.AddMinutes(90), "Učionica 101"));

    [Test]
    public async Task DemoTeacher_OfErs_CreatesSession()
    {
        using var client = SignedInAs(DemoData.DemoTeacherId);

        var response = await CreateOnErsAsync(client);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }

    [Test]
    public async Task DemoAssistant_RemovedFromErs_IsForbidden()
    {
        using var client = SignedInAs(DemoData.DemoAssistantId);

        var response = await CreateOnErsAsync(client);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task DemoStudent_IsForbidden()
    {
        using var client = SignedInAs(DemoData.DemoStudentId);

        var response = await CreateOnErsAsync(client);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }
}

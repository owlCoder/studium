using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Staff;
using Infrastructure.Demo;
using Infrastructure.Identity;
using Infrastructure.Submissions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// ST-014 preko HTTP-a, nad demo podacima ST-013 (zadatak na ERS izvođenju, demo nastavnik angažovan).
/// Predaja 5 je nepregledana u demo podacima.
/// </summary>
[TestFixture]
public class ReviewEndpointTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private InMemorySessionReader _sessions = null!;
    private InMemoryAccountStatusReader _accounts = null!;

    private static readonly Guid Predaja = SubmissionReviewDemo.SubmissionId(5);
    private static readonly Guid StudentVlasnik = SubmissionReviewDemo.StudentId(5);
    private static readonly string OverviewUrl = $"/api/zadaci/{SubmissionReviewDemo.TaskId}/pregled-predaja";

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
        _sessions = _factory.Services.GetRequiredService<InMemorySessionReader>();
        _accounts = _factory.Services.GetRequiredService<InMemoryAccountStatusReader>();
        SubmissionReviewDemo.Seed(
            _factory.Services.GetRequiredService<InMemorySubmissionReviewStore>(),
            DemoActivities.ErsOfferingId);
    }

    [TearDown]
    public void TearDown() => _factory.Dispose();

    // --- Pozitivni ---

    [Test]
    public async Task Nastavnik_CuvaIObjavljuje_StudentVidi_ST013BrojiKaoPregledano()
    {
        using var teacher = ClientFor(DemoData.DemoTeacherId);

        var draft = await teacher.PostAsJsonAsync("/api/reviews/drafts",
            new { radId = Predaja, komentar = "Doraditi zaključak.", outcome = "PotrebnaDorada" });
        Assert.That(draft.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var publish = await teacher.PostAsJsonAsync("/api/reviews/publish",
            new { radId = Predaja, outcome = "PotrebnaDorada", noviRok = DateTime.UtcNow.AddDays(7) });
        Assert.That(publish.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using var student = ClientFor(StudentVlasnik);
        using var review = JsonDocument.Parse(await student.GetStringAsync($"/api/reviews/{Predaja}"));
        Assert.That(review.RootElement.GetProperty("outcome").GetString(), Is.EqualTo("PotrebnaDorada"));
        Assert.That(review.RootElement.GetProperty("komentar").GetString(), Is.EqualTo("Doraditi zaključak."));

        // Demo: 4 pregledane i 3 nepregledane; objavom predaje 5 postaje 5 i 2.
        using var overview = JsonDocument.Parse(await teacher.GetStringAsync(OverviewUrl));
        var counts = overview.RootElement.GetProperty("counts");
        Assert.That((counts.GetProperty("unreviewed").GetInt32(), counts.GetProperty("reviewed").GetInt32()),
            Is.EqualTo((2, 5)));
    }

    [Test]
    public async Task IshodKaoBroj_JosUvekSePrihvata()
    {
        using var teacher = ClientFor(DemoData.DemoTeacherId);

        var draft = await teacher.PostAsJsonAsync("/api/reviews/drafts", new { radId = Predaja, komentar = "Ok", outcome = 0 });

        Assert.That(draft.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Nacrt_NePovecavaBrojPregledanih()
    {
        using var teacher = ClientFor(DemoData.DemoTeacherId);
        await teacher.PostAsJsonAsync("/api/reviews/drafts", new { radId = Predaja, komentar = "Radna verzija" });

        using var overview = JsonDocument.Parse(await teacher.GetStringAsync(OverviewUrl));
        Assert.That(overview.RootElement.GetProperty("counts").GetProperty("reviewed").GetInt32(), Is.EqualTo(4));
    }

    // --- Negativni ---

    [Test]
    public async Task BezSesije_401()
    {
        using var anon = _factory.CreateClient();

        var response = await anon.PostAsJsonAsync("/api/reviews/drafts", new { radId = Predaja, komentar = "x" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Student_NeMozeDaNapraviPregledZaSvojuPredaju_403()
    {
        using var student = ClientFor(StudentVlasnik);

        var draft = await student.PostAsJsonAsync("/api/reviews/drafts",
            new { radId = Predaja, komentar = "Sam sebi", outcome = "Prihvacen" });

        Assert.That(draft.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task NepostojecaPredaja_404()
    {
        using var teacher = ClientFor(DemoData.DemoTeacherId);

        var draft = await teacher.PostAsJsonAsync("/api/reviews/drafts", new { radId = Guid.NewGuid(), komentar = "x" });

        Assert.That(draft.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task PrihvacenSaNovimRokom_400()
    {
        using var teacher = ClientFor(DemoData.DemoTeacherId);
        await teacher.PostAsJsonAsync("/api/reviews/drafts", new { radId = Predaja, komentar = "Ok" });

        var publish = await teacher.PostAsJsonAsync("/api/reviews/publish",
            new { radId = Predaja, outcome = "Prihvacen", noviRok = DateTime.UtcNow.AddDays(7) });

        Assert.That(publish.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task DrugaObjava_409()
    {
        using var teacher = ClientFor(DemoData.DemoTeacherId);
        await teacher.PostAsJsonAsync("/api/reviews/drafts", new { radId = Predaja, komentar = "Ok" });
        await teacher.PostAsJsonAsync("/api/reviews/publish", new { radId = Predaja, outcome = "Prihvacen" });

        var again = await teacher.PostAsJsonAsync("/api/reviews/publish", new { radId = Predaja, outcome = "Prihvacen" });

        Assert.That(again.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task DrugiStudent_NeVidiTudjPregled_403()
    {
        using var teacher = ClientFor(DemoData.DemoTeacherId);
        await teacher.PostAsJsonAsync("/api/reviews/drafts", new { radId = Predaja, komentar = "Ok" });
        await teacher.PostAsJsonAsync("/api/reviews/publish", new { radId = Predaja, outcome = "Prihvacen" });

        using var drugi = ClientFor(SubmissionReviewDemo.StudentId(6));
        var response = await drugi.GetAsync($"/api/reviews/{Predaja}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task StudentNeVidiNacrt_404()
    {
        using var teacher = ClientFor(DemoData.DemoTeacherId);
        await teacher.PostAsJsonAsync("/api/reviews/drafts", new { radId = Predaja, komentar = "Radna verzija" });

        using var student = ClientFor(StudentVlasnik);
        var response = await student.GetAsync($"/api/reviews/{Predaja}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    private HttpClient ClientFor(Guid userId)
    {
        var token = Guid.NewGuid().ToString("N");
        _sessions.Register(token, userId);
        _accounts.Activate(userId);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}

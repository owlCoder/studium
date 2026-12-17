using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Domain;
using Infrastructure.Demo;
using Infrastructure.Identity;
using Infrastructure.Submissions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// ST-013 (tim 8): HTTP pregled pristiglih radova nad pravim servisom, memorijskim skladištem
/// i evidencijom angažovanja (ST-005, US-7.2). Podaci su sintetički primer iz specifikacije.
/// </summary>
[TestFixture]
public sealed class SubmissionReviewEndpointTests
{
    private static readonly string ReviewUrl = $"/api/zadaci/{SubmissionReviewDemo.TaskId}/pregled-predaja";

    private WebApplicationFactory<Program> _factory = null!;
    private InMemorySessionReader _sessions = null!;
    private InMemoryAccountStatusReader _accounts = null!;
    private InMemorySubmissionReviewStore _store = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
        _sessions = _factory.Services.GetRequiredService<InMemorySessionReader>();
        _accounts = _factory.Services.GetRequiredService<InMemoryAccountStatusReader>();
        _store = _factory.Services.GetRequiredService<InMemorySubmissionReviewStore>();
        SubmissionReviewDemo.Seed(_store, DemoActivities.ErsOfferingId);
    }

    [TearDown]
    public void TearDown() => _factory.Dispose();

    // --- Pozitivni ---

    [Test]
    public async Task NastavnikNaIzvodjenju_DobijaTriListeIBrojaceIzPrimeraSpecifikacije()
    {
        using var client = ClientFor(DemoData.DemoTeacherId);

        using var doc = JsonDocument.Parse(await client.GetStringAsync(ReviewUrl));
        var root = doc.RootElement;
        var counts = root.GetProperty("counts");

        Assert.Multiple(() =>
        {
            Assert.That(counts.GetProperty("withoutSubmission").GetInt32(), Is.EqualTo(3));
            Assert.That(counts.GetProperty("unreviewed").GetInt32(), Is.EqualTo(3));
            Assert.That(counts.GetProperty("reviewed").GetInt32(), Is.EqualTo(4));
            // Brojač i lista iz istog kriterijuma.
            Assert.That(root.GetProperty("withoutSubmission").GetArrayLength(), Is.EqualTo(3));
            Assert.That(root.GetProperty("unreviewed").GetArrayLength(), Is.EqualTo(3));
            Assert.That(root.GetProperty("reviewed").GetArrayLength(), Is.EqualTo(4));
        });
    }

    [Test]
    public async Task StudentBezPredaje_NemaFiktivniRad_AStudentSaPredajomImaVezuKaRadu()
    {
        using var client = ClientFor(DemoData.DemoTeacherId);

        using var doc = JsonDocument.Parse(await client.GetStringAsync(ReviewUrl));
        var without = doc.RootElement.GetProperty("withoutSubmission")[0];
        var unreviewed = doc.RootElement.GetProperty("unreviewed")[0];

        Assert.Multiple(() =>
        {
            Assert.That(without.GetProperty("submissionId").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(without.GetProperty("contentUrl").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(unreviewed.GetProperty("contentUrl").GetString(), Does.StartWith("https://example.test/rad-"));
            Assert.That(unreviewed.GetProperty("status").GetString(), Is.EqualTo(nameof(SubmissionStatus.Pending)));
        });
    }

    [Test]
    public async Task NastavnikOtvaraKonkretnuPredaju()
    {
        using var client = ClientFor(DemoData.DemoTeacherId);

        var response = await client.GetAsync($"/api/predaje/{SubmissionReviewDemo.SubmissionId(5)}");
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(doc.RootElement.GetProperty("memberName").GetString(), Is.EqualTo("Student 5"));
            Assert.That(doc.RootElement.GetProperty("contentUrl").GetString(), Is.EqualTo("https://example.test/rad-5"));
            Assert.That(doc.RootElement.GetProperty("status").GetString(), Is.EqualTo(nameof(SubmissionStatus.Pending)));
        });
    }

    [Test]
    public async Task PromenaStanjaPregleda_VidiSeVecPriSledecemZahtevu()
    {
        using var client = ClientFor(DemoData.DemoTeacherId);
        await client.GetStringAsync(ReviewUrl);

        _store.SetStatus(SubmissionReviewDemo.SubmissionId(5), SubmissionStatus.Accepted);

        using var doc = JsonDocument.Parse(await client.GetStringAsync(ReviewUrl));
        var counts = doc.RootElement.GetProperty("counts");
        Assert.That(
            (counts.GetProperty("unreviewed").GetInt32(), counts.GetProperty("reviewed").GetInt32()),
            Is.EqualTo((2, 5)));
    }

    // --- Negativni ---

    [Test]
    public async Task BezSesije_401()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(ReviewUrl);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Student_403_INeDobijaPodatke()
    {
        using var client = ClientFor(DemoData.DemoStudentId);

        var response = await client.GetAsync(ReviewUrl);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(body, Does.Not.Contain("Student 1"));
        });
    }

    [Test]
    public async Task UklonjenoAngazovanje_403_IZaListuIZaPojedinacnuPredaju()
    {
        // Demo asistentkinja je uklonjena sa ERS (US-7.8).
        using var client = ClientFor(DemoData.DemoAssistantId);

        var list = await client.GetAsync(ReviewUrl);
        var single = await client.GetAsync($"/api/predaje/{SubmissionReviewDemo.SubmissionId(1)}");

        Assert.Multiple(() =>
        {
            Assert.That(list.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(single.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        });
    }

    // --- Granični ---

    [Test]
    public async Task NepoznatZadatakIliPredaja_404()
    {
        using var client = ClientFor(DemoData.DemoTeacherId);

        var task = await client.GetAsync($"/api/zadaci/{Guid.NewGuid()}/pregled-predaja");
        var submission = await client.GetAsync($"/api/predaje/{Guid.NewGuid()}");

        Assert.Multiple(() =>
        {
            Assert.That(task.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(submission.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        });
    }

    [Test]
    public async Task ZadatakBezIjednePredaje_SviStudentiSuBezPredaje()
    {
        var taskId = Guid.NewGuid();
        _store.AddTask(new global::Application.Submissions.ReviewTask(taskId, DemoActivities.ErsOfferingId, "Prazan zadatak"));
        using var client = ClientFor(DemoData.DemoTeacherId);

        using var doc = JsonDocument.Parse(await client.GetStringAsync($"/api/zadaci/{taskId}/pregled-predaja"));
        var counts = doc.RootElement.GetProperty("counts");

        Assert.That(
            (counts.GetProperty("withoutSubmission").GetInt32(),
             counts.GetProperty("unreviewed").GetInt32(),
             counts.GetProperty("reviewed").GetInt32()),
            Is.EqualTo((10, 0, 0)));
    }

    // --- Filter (Bez predaje / Nepregledano / Pregledano) ---

    [TestCase("bez-predaje", 3, new[] { "Student 8", "Student 9", "Student 10" })]
    [TestCase("nepregledano", 3, new[] { "Student 5", "Student 6", "Student 7" })]
    [TestCase("pregledano", 4, new[] { "Student 1", "Student 2", "Student 3", "Student 4" })]
    public async Task Filter_VracaSamoIzabranuListu_IStanjeSvakogReda(string filter, int expected, string[] names)
    {
        using var client = ClientFor(DemoData.DemoTeacherId);

        using var doc = JsonDocument.Parse(await client.GetStringAsync($"{ReviewUrl}?filter={filter}"));
        var root = doc.RootElement;
        var items = root.GetProperty("items").EnumerateArray().ToList();

        Assert.Multiple(() =>
        {
            Assert.That(root.GetProperty("filter").GetString(), Is.EqualTo(filter));
            Assert.That(items, Has.Count.EqualTo(expected));
            Assert.That(items.Select(i => i.GetProperty("fullName").GetString()), Is.EqualTo(names));
            Assert.That(items.Select(i => i.GetProperty("state").GetString()), Has.All.EqualTo(filter));
            // Ostale liste se ne vraćaju uz filter.
            Assert.That(root.TryGetProperty("withoutSubmission", out _), Is.False);
        });
    }

    [Test]
    public async Task Filter_BrojaciOstajuZaSveTriKategorije()
    {
        using var client = ClientFor(DemoData.DemoTeacherId);

        using var doc = JsonDocument.Parse(await client.GetStringAsync($"{ReviewUrl}?filter=nepregledano"));
        var counts = doc.RootElement.GetProperty("counts");

        Assert.That(
            (counts.GetProperty("withoutSubmission").GetInt32(),
             counts.GetProperty("unreviewed").GetInt32(),
             counts.GetProperty("reviewed").GetInt32()),
            Is.EqualTo((3, 3, 4)));
    }

    [Test]
    public async Task RedPregleda_ImaStudentaVremePredajeIStanje()
    {
        using var client = ClientFor(DemoData.DemoTeacherId);

        using var doc = JsonDocument.Parse(await client.GetStringAsync(ReviewUrl));
        var reviewed = doc.RootElement.GetProperty("reviewed")[3];
        var without = doc.RootElement.GetProperty("withoutSubmission")[0];

        Assert.Multiple(() =>
        {
            Assert.That(reviewed.GetProperty("fullName").GetString(), Is.EqualTo("Student 4"));
            Assert.That(reviewed.GetProperty("submittedAt").GetDateTime(),
                Is.EqualTo(new DateTime(2026, 12, 1, 20, 4, 0, DateTimeKind.Utc)));
            Assert.That(reviewed.GetProperty("state").GetString(), Is.EqualTo("pregledano"));
            Assert.That(reviewed.GetProperty("status").GetString(), Is.EqualTo(nameof(SubmissionStatus.NeedsRevision)));
            // Student bez predaje nema vreme predaje, ali ima stanje.
            Assert.That(without.GetProperty("submittedAt").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(without.GetProperty("state").GetString(), Is.EqualTo("bez-predaje"));
        });
    }

    [Test]
    public async Task Filter_NeOsetljivNaVelikaSlova()
    {
        using var client = ClientFor(DemoData.DemoTeacherId);

        using var doc = JsonDocument.Parse(await client.GetStringAsync($"{ReviewUrl}?filter=PREGLEDANO"));

        Assert.That(doc.RootElement.GetProperty("items").GetArrayLength(), Is.EqualTo(4));
    }

    [TestCase("svi")]
    [TestCase("Reviewed")]
    [TestCase("")]
    public async Task NepoznatFilter_400(string filter)
    {
        using var client = ClientFor(DemoData.DemoTeacherId);

        var response = await client.GetAsync($"{ReviewUrl}?filter={filter}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task FilterBezPravaPristupa_IdalJe401I403()
    {
        using var anonymous = _factory.CreateClient();
        using var student = ClientFor(DemoData.DemoStudentId);

        var noSession = await anonymous.GetAsync($"{ReviewUrl}?filter=pregledano");
        var forbidden = await student.GetAsync($"{ReviewUrl}?filter=pregledano");

        Assert.Multiple(() =>
        {
            Assert.That(noSession.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(forbidden.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        });
    }

    [Test]
    public async Task FilterNaZadatkuBezPredaja_PraznaListaNepregledanih()
    {
        var taskId = Guid.NewGuid();
        _store.AddTask(new global::Application.Submissions.ReviewTask(taskId, DemoActivities.ErsOfferingId, "Prazan zadatak"));
        using var client = ClientFor(DemoData.DemoTeacherId);

        using var doc = JsonDocument.Parse(
            await client.GetStringAsync($"/api/zadaci/{taskId}/pregled-predaja?filter=nepregledano"));

        Assert.That(doc.RootElement.GetProperty("items").GetArrayLength(), Is.EqualTo(0));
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

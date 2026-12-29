using Stopwatch = System.Diagnostics.Stopwatch;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.Activities;
using Application.Enrollments;
using Application.Home;
using Domain.Activities;
using Infrastructure.Dashboard;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Acceptance;

[TestFixture]
[Category("Acceptance")]
public sealed class HomeEndpointAcceptanceTests
{
    private St007Scenario _scenario = new();

    [SetUp]
    public void SetUp()
    {
        _scenario = new St007Scenario();
    }

    private WebApplicationFactory<Program> StartApi()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureTestServices(services =>
                {
                    services.AddSingleton<IStudentOfferingsReader>(_ => _scenario.CreateStudentReader());
                    services.AddSingleton<IActivityReader>(_scenario.Activities);
                    services.AddSingleton<IActivitySubmissionReader>(_scenario.Activities);
                });
            });
    }

    private static HttpClient LoggedInStudent(WebApplicationFactory<Program> api)
    {
        var token = Guid.NewGuid().ToString("N");
        api.Services.GetRequiredService<JsonSessionReader>().Register(token, St007Scenario.StudentId);
        api.Services.GetRequiredService<JsonAccountStatusReader>().Activate(St007Scenario.StudentId);

        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<HomeOverviewDto> GetHome(HttpClient client)
    {
        var response = await client.GetAsync("/pocetna");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        return await response.Content.ReadFromJsonAsync<HomeOverviewDto>() is HomeOverviewDto home ? home : new HomeOverviewDto();
    }

    [Test]
    public async Task Http_StudentIzDvaPredmeta_VidiObaPredmetaIBrojOtvorenihZadataka()
    {
        var ers = _scenario.AddEnrolledOffering("ERS", "Elementi razvoja softvera");
        var oib = _scenario.AddEnrolledOffering("OIB", "Osnove informacione bezbednosti");
        var taskId = Guid.NewGuid();
        _scenario.Activities.Add(new Activity(taskId, ers, SupportedFeatures.Assignment, true, DateTimeOffset.UtcNow.AddDays(7)));
        using var api = StartApi();
        using var client = LoggedInStudent(api);

        var home = await GetHome(client);

        Assert.Multiple(() =>
        {
            Assert.That(home.Enrolled.Select(x => x.OfferingId), Is.EquivalentTo(new[] { ers, oib }));
            Assert.That(home.Enrolled.Single(x => x.OfferingId == ers).OpenActivities, Is.EqualTo(1));
            Assert.That(home.Enrolled.Single(x => x.OfferingId == oib).OpenActivities, Is.EqualTo(0));
            Assert.That(home.Enrolled.Single(x => x.OfferingId == ers).Links.Select(l => l.Href),
                Does.Contain($"/offerings/{ers}/assignments"));
            Assert.That(home.Enrolled.Single(x => x.OfferingId == ers).OpenTasks.Select(t => t.Href),
                Is.EqualTo(new[] { $"/offerings/{ers}/assignments/{taskId}" }));
            Assert.That(home.Enrolled.Single(x => x.OfferingId == oib).OpenTasks, Is.Empty);
        });
    }

    [Test]
    public async Task Http_PromenaRoka_VidiSeVecPriSledecemZahtevu()
    {
        var ers = _scenario.AddEnrolledOffering("ERS", "Elementi razvoja softvera");
        var taskId = Guid.NewGuid();
        _scenario.Activities.Add(new Activity(taskId, ers, SupportedFeatures.Assignment, true,
            DateTimeOffset.UtcNow.AddDays(2)));
        using var api = StartApi();
        using var client = LoggedInStudent(api);

        var before = await GetHome(client);
        _scenario.Activities.ChangeDeadline(taskId, DateTimeOffset.UtcNow.AddMinutes(-5));
        var after = await GetHome(client);

        Assert.Multiple(() =>
        {
            Assert.That(before.Enrolled.Single().OpenActivities, Is.EqualTo(1));
            Assert.That(after.Enrolled.Single().OpenActivities, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task Http_PocetnaSeNeKesira()
    {
        _scenario.AddEnrolledOffering("ERS", "Elementi razvoja softvera");
        using var api = StartApi();
        using var client = LoggedInStudent(api);

        var response = await client.GetAsync("/pocetna");
        var headers = response.Headers.ToString() + response.Content.Headers.ToString();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(headers, Does.Not.Contain("max-age").IgnoreCase);
            Assert.That(headers, Does.Not.Contain("public").IgnoreCase);
            Assert.That(headers, Does.Not.Contain("ETag").IgnoreCase);
            Assert.That(headers, Does.Not.Contain("Expires").IgnoreCase);
            Assert.That(headers, Does.Not.Contain("Last-Modified").IgnoreCase);
        });
    }

    [Test]
    public async Task Http_VremeOdgovora_ZaKorisnikaSa10Izvodjenja()
    {
        var offerings = Enumerable.Range(1, 10)
            .Select(i => _scenario.AddEnrolledOffering($"P{i:00}", $"Predmet {i:00}"))
            .ToArray();
        foreach (var offeringId in offerings)
        {
            for (var t = 0; t < 5; t++)
            {
                _scenario.Activities.Add(new Activity(Guid.NewGuid(), offeringId, SupportedFeatures.Assignment, true,
                    DateTimeOffset.UtcNow.AddDays(t + 1)));
            }
        }
        using var api = StartApi();
        using var client = LoggedInStudent(api);

        // Zagrevanje: prvi zahtev uključuje pokretanje i JIT, pa se ne meri.
        var warmUp = await GetHome(client);
        Assert.That(warmUp.Enrolled, Has.Count.EqualTo(10));

        const int runs = 20;
        var timings = new List<double>(runs);
        for (var i = 0; i < runs; i++)
        {
            var watch = Stopwatch.StartNew();
            var response = await client.GetAsync("/pocetna");
            await response.Content.ReadAsByteArrayAsync();
            watch.Stop();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            timings.Add(watch.Elapsed.TotalMilliseconds);
        }

        timings.Sort();
        var median = timings[runs / 2];
        var p95 = timings[(int)Math.Ceiling(runs * 0.95) - 1];
        var max = timings[^1];

        TestContext.Out.WriteLine(
            $"US-7.12 | GET /pocetna, 10 izvođenja, 50 aktivnosti, {runs} merenja: " +
            $"medijana {median:F1} ms, p95 {p95:F1} ms, max {max:F1} ms");
    }
}

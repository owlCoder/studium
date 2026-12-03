using System.Net;
using System.Net.Http.Json;
using Application.TeamActivities;
using Domain.TeamActivities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NUnit.Framework;

namespace Tests.Integration;

[TestFixture]
public sealed class ListTeamActivitiesEndpointTests
{
    private const string ListTeamActivitiesPath = "/ListTeamActivities";
    private const string ExistingOfferingSlug = "ERS-2026-27-00001";
    private static readonly DateTime Start = new(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime End = new(2026, 3, 15, 23, 59, 0, DateTimeKind.Utc);

    private sealed record CreateTeamActivityBody(
        string Name,
        string Description,
        DateTime StartDate,
        DateTime EndDate);

    private sealed record ActivityResponse(
        Guid Id,
        Guid OfferingId,
        string Name,
        string Description,
        DateTime StartDate,
        DateTime EndDate);

    private static string CreateTeamActivityPath(string contextSlug) => $"/Course/{contextSlug}/CreateTeamActivity";

    private static CreateTeamActivityBody ValidBody(
        string name = "Timski projekat",
        DateTime? startDate = null,
        DateTime? endDate = null) =>
        new(name, "Prva faza", startDate ?? Start, endDate ?? End);

    private static WebApplicationFactory<Program> CreateFactory() => new();

    private static WebApplicationFactory<Program> CreateFactoryWithRepository(ITeamActivityRepository repository) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ITeamActivityRepository>();
                services.AddSingleton(repository);
            }));

    private sealed class CanceledTeamActivityRepository : ITeamActivityRepository
    {
        public Task<TeamActivityAddResult> AddAsync(
            TeamActivity? activity,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(TeamActivityAddResult.Canceled());

        public Task<TeamActivityListResult> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(TeamActivityListResult.Canceled());
    }

    [Test]
    public async Task GetListTeamActivities_WhenThereAreNoActivities_ReturnsEmptyArray()
    {
        using var factory = CreateFactory();
        using var client = SessionClients.CreateForTeacher(factory);

        var response = await client.GetAsync(ListTeamActivitiesPath);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var activities = await response.Content.ReadFromJsonAsync<ActivityResponse[]>();

        Assert.That(activities, Is.Empty);
    }

    [Test]
    public async Task GetListTeamActivities_ReturnsCreatedActivity()
    {
        using var factory = CreateFactory();
        using var client = SessionClients.CreateForTeacher(factory);

        var created = await client.PostAsJsonAsync(
            CreateTeamActivityPath(ExistingOfferingSlug),
            ValidBody());
        Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var posted = await created.Content.ReadFromJsonAsync<ActivityResponse>();

        var activities = await client.GetFromJsonAsync<ActivityResponse[]>(ListTeamActivitiesPath);

        Assert.That(activities, Is.Not.Null);
        Assert.That(activities, Has.Length.EqualTo(1));
        Assert.That(activities![0].Id, Is.EqualTo(posted!.Id));
        Assert.That(activities[0].Name, Is.EqualTo("Timski projekat"));
    }

    [Test]
    public async Task GetListTeamActivities_ReturnsActivitiesOrderedByStartDate()
    {
        using var factory = CreateFactory();
        using var client = SessionClients.CreateForTeacher(factory);

        var later = await client.PostAsJsonAsync(
            CreateTeamActivityPath(ExistingOfferingSlug),
            ValidBody(name: "Kasnija", startDate: Start.AddDays(10), endDate: End.AddDays(10)));
        var earlier = await client.PostAsJsonAsync(
            CreateTeamActivityPath(ExistingOfferingSlug),
            ValidBody(name: "Ranija"));

        Assert.Multiple(() =>
        {
            Assert.That(later.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(earlier.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        });

        var activities = await client.GetFromJsonAsync<ActivityResponse[]>(ListTeamActivitiesPath);

        Assert.That(activities, Is.Not.Null);
        Assert.That(
            activities!.Select(activity => activity.Name),
            Is.EqualTo(new[] { "Ranija", "Kasnija" }));
    }

    [Test]
    public async Task GetListTeamActivities_WhenRepositoryReturnsCanceled_Returns499()
    {
        using var factory = CreateFactoryWithRepository(new CanceledTeamActivityRepository());
        using var client = SessionClients.CreateForTeacher(factory);

        var response = await client.GetAsync(ListTeamActivitiesPath);

        // 499 = klijent je zatvorio zahtev; mapiranje iz Program.cs za
        // neuspešan ListTeamActivitiesResult mora ostati na ovom statusu.
        Assert.That(
            (int)response.StatusCode,
            Is.EqualTo(StatusCodes.Status499ClientClosedRequest));
    }

    [Test]
    public async Task GetListTeamActivities_WithoutSession_ReturnsUnauthorized()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(ListTeamActivitiesPath);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
}

using System.Net;
using System.Net.Http.Json;
using Application.TeamActivities;
using Infrastructure.Demo;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Integration;

[TestFixture]
public sealed class CreateTeamActivityEndpointTests
{
    private static readonly Guid ExistingOfferingId = DemoActivityOfferings.ErsOfferingId;
    private const string ExistingOfferingSlug = "ERS-2026-27-00001";
    private const string CatalogCourseSlug = "ERS-11111";
    private const string MissingContextSlug = "XXX-33333";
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

    private static async Task AssertNothingStoredAsync(WebApplicationFactory<Program> factory)
    {
        var repository = factory.Services.GetRequiredService<ITeamActivityRepository>();

        var stored = await repository.ListAsync();

        Assert.That(stored.IsSuccess, Is.True);
        Assert.That(stored.Activities, Is.Empty);
    }

    [Test]
    public async Task PostCreateTeamActivity_ForExistingOfferingSlug_ReturnsCreated()
    {
        using var factory = CreateFactory();
        using var client = SessionClients.CreateForTeacher(factory);

        var response = await client.PostAsJsonAsync(
            CreateTeamActivityPath(ExistingOfferingSlug),
            ValidBody());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(response.Headers.Location, Is.Null);

        var created = await response.Content.ReadFromJsonAsync<ActivityResponse>();
        Assert.That(created, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(created!.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(created.OfferingId, Is.EqualTo(ExistingOfferingId));
            Assert.That(created.Name, Is.EqualTo("Timski projekat"));
            Assert.That(created.Description, Is.EqualTo("Prva faza"));
            Assert.That(created.StartDate, Is.EqualTo(Start));
            Assert.That(created.EndDate, Is.EqualTo(End));
        });
    }

    [Test]
    public async Task PostCreateTeamActivity_WithCatalogCourseSlug_ReturnsNotFound()
    {
        using var factory = CreateFactory();
        using var client = SessionClients.CreateForTeacher(factory);

        var response = await client.PostAsJsonAsync(
            CreateTeamActivityPath(CatalogCourseSlug),
            ValidBody());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task PostCreateTeamActivity_ForUnknownOfferingSlug_ReturnsNotFoundAndDoesNotStore()
    {
        using var factory = CreateFactory();
        using var client = SessionClients.CreateForTeacher(factory);

        var response = await client.PostAsJsonAsync(
            CreateTeamActivityPath(MissingContextSlug),
            ValidBody());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        await AssertNothingStoredAsync(factory);
    }

    [Test]
    public async Task PostCreateTeamActivity_WithBlankName_ReturnsBadRequestAndDoesNotStore()
    {
        using var factory = CreateFactory();
        using var client = SessionClients.CreateForTeacher(factory);

        var response = await client.PostAsJsonAsync(
            CreateTeamActivityPath(ExistingOfferingSlug),
            ValidBody(name: " "));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        await AssertNothingStoredAsync(factory);
    }

    [Test]
    public async Task PostCreateTeamActivity_WithReversedInterval_ReturnsBadRequestAndDoesNotStore()
    {
        using var factory = CreateFactory();
        using var client = SessionClients.CreateForTeacher(factory);

        var response = await client.PostAsJsonAsync(
            CreateTeamActivityPath(ExistingOfferingSlug),
            ValidBody(startDate: End, endDate: Start));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        await AssertNothingStoredAsync(factory);
    }

    [Test]
    public async Task PostCreateTeamActivity_WithRawIdentifier_ReturnsNotFound()
    {
        using var factory = CreateFactory();
        using var client = SessionClients.CreateForTeacher(factory);

        var response = await client.PostAsJsonAsync(
            CreateTeamActivityPath(ExistingOfferingId.ToString()),
            ValidBody());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        await AssertNothingStoredAsync(factory);
    }

    [Test]
    public async Task PostCreateTeamActivity_WithLowercaseSlug_ReturnsCreated()
    {
        using var factory = CreateFactory();
        using var client = SessionClients.CreateForTeacher(factory);

        var response = await client.PostAsJsonAsync(
            CreateTeamActivityPath(ExistingOfferingSlug.ToLowerInvariant()),
            ValidBody());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var created = await response.Content.ReadFromJsonAsync<ActivityResponse>();
        Assert.That(created!.OfferingId, Is.EqualTo(ExistingOfferingId));
    }

    [Test]
    public async Task PostCreateTeamActivity_WithoutSession_ReturnsUnauthorized()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            CreateTeamActivityPath(ExistingOfferingSlug),
            ValidBody());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        await AssertNothingStoredAsync(factory);
    }

    [Test]
    public async Task PostCreateTeamActivity_ByStudent_ReturnsForbidden()
    {
        using var factory = CreateFactory();
        using var client = SessionClients.CreateForStudent(factory);

        var response = await client.PostAsJsonAsync(
            CreateTeamActivityPath(ExistingOfferingSlug),
            ValidBody());

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        await AssertNothingStoredAsync(factory);
    }
}

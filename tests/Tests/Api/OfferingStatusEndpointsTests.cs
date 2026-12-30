using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.Users;
using Domain.Academic;
using Domain.Users;
using Application.Academic;
using Infrastructure.Identity;
using Infrastructure.Users;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NUnit.Framework;
using Application.Staff;
using Infrastructure.Demo;

namespace Tests.Api;

/// <summary>
/// ST-004: veb ulaz GET /offerings/statuses – 401, 403, 400 i 200 kroz pravi Api.
/// Bez izuzetaka, bez null vrednosti i bez operatora !.
/// </summary>
[TestFixture]
public sealed class OfferingStatusEndpointsTests
{
    private sealed record StatusDto(Guid OfferingId, string State, bool IsArchived);

    private static User ActiveUser(string username, UserRole role)
    {
        var user = new User(Guid.NewGuid(), "Ime", "Prezime", username, role);
        user.Activate(new DateTimeOffset(2026, 12, 10, 1, 0, 0, TimeSpan.Zero));
        return user;
    }

    private static WebApplicationFactory<Program> CreateFactory(params User[] users)
    {
        var repository = new InMemoryUserRepository(users);

        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IUserRepository>();
                    services.AddSingleton<IUserRepository>(repository);
                });
            });
    }

    private static HttpClient ClientFor(WebApplicationFactory<Program> factory, Guid userId)
    {
        var token = Guid.NewGuid().ToString("N");
        factory.Services.GetRequiredService<JsonSessionReader>().Register(token, userId);

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    // upisuje izvođenje u istu evidenciju koju koristi Api; vraća Guid.Empty ako nije uspelo
    private static async Task<Guid> AddOffering(
    WebApplicationFactory<Program> factory)
    {
        var years = factory.Services
            .GetRequiredService<IAcademicYearRepository>();

        var yearResult = AcademicYear.Create(
            Guid.NewGuid(),
            $"Test-{Guid.NewGuid():N}",
            new DateTime(2026, 10, 1),
            new DateTime(2027, 9, 30));

        if (yearResult.Value is not AcademicYear year)
        {
            return Guid.Empty;
        }

        if (!await years.TryAddAsync(year))
        {
            return Guid.Empty;
        }

        var created = CourseOffering.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            year.Id);

        if (created.Value is not CourseOffering offering)
        {
            return Guid.Empty;
        }

        var repository = factory.Services
            .GetRequiredService<ICourseOfferingRepository>();

        return await repository.TryAddAsync(offering)
            ? offering.Id
            : Guid.Empty;
    }

    [Test]
    public async Task WithoutSession_Returns401()
    {
        using var factory = CreateFactory(ActiveUser("admin", UserRole.Administrator));
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/offerings/statuses?ids={Guid.NewGuid()}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task AsStudent_Returns403()
    {
        var student = ActiveUser("student", UserRole.Student);
        using var factory = CreateFactory(ActiveUser("admin", UserRole.Administrator), student);
        using var client = ClientFor(factory, student.Id);

        using var response = await client.GetAsync($"/offerings/statuses?ids={Guid.NewGuid()}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task AsAdmin_WithoutIds_Returns400()
    {
        var admin = ActiveUser("admin", UserRole.Administrator);
        using var factory = CreateFactory(admin);
        using var client = ClientFor(factory, admin.Id);

        using var response = await client.GetAsync("/offerings/statuses");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task AsAdmin_ExistingOffering_Returns200WithState()
    {
        var admin = ActiveUser("admin", UserRole.Administrator);
        using var factory = CreateFactory(admin);
        using var client = ClientFor(factory, admin.Id);
        var offeringId = await AddOffering(factory);
        Assert.That(offeringId, Is.Not.EqualTo(Guid.Empty), "Izvođenje za test nije upisano.");

        using var response = await client.GetAsync($"/offerings/statuses?ids={offeringId}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        if (await response.Content.ReadFromJsonAsync<List<StatusDto>>() is not List<StatusDto> body)
        {
            Assert.Fail("Odgovor nema listu stanja.");
            return;
        }

        Assert.That(body, Is.EqualTo(new[] { new StatusDto(offeringId, "U pripremi", false) }));
    }

    [Test]
    public async Task AsAdmin_AfterApiRestart_OfferingRemainsAvailable()
    {
        var admin = ActiveUser("admin", UserRole.Administrator);

        Guid offeringId;

        using (var firstFactory = CreateFactory(admin))
        {
            offeringId = await AddOffering(firstFactory);

            Assert.That(offeringId, Is.Not.EqualTo(Guid.Empty));
        }

        using var secondFactory = CreateFactory(admin);
        using var client = ClientFor(secondFactory, admin.Id);

        using var response = await client.GetAsync(
            $"/offerings/statuses?ids={offeringId}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var body = await response.Content
            .ReadFromJsonAsync<List<StatusDto>>();

        Assert.That(body, Is.EqualTo(new[]
        {
        new StatusDto(offeringId, "U pripremi", false)
    }));
    }

    [Test]
    public async Task Startup_LoadsInitialDataAndStaffAccounts()
    {
        var admin = ActiveUser("admin", UserRole.Administrator);

        using var factory = CreateFactory(admin);
        using var client = factory.CreateClient();

        var directory = factory.Services
            .GetRequiredService<IUserDirectory>();

        var staff = await directory.ListByIdAsync(
            InitialAcademicData.PetarId);

        Assert.That(staff, Has.Count.EqualTo(1));
        Assert.That(staff.Select(u => u.IsActive),
            Is.EqualTo(new[] { true }));

        var years = factory.Services
            .GetRequiredService<IAcademicYearRepository>();

        var result = await years.ListByIdAsync(
            InitialAcademicData.PreviousYearId);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value, Has.Count.EqualTo(1));

        var assignments = factory.Services
            .GetRequiredService<ITeachingAssignmentRepository>();

        var active = await assignments.ListActiveByOfferingAsync(
            InitialAcademicData.ErsPreviousOfferingId);

        Assert.That(active.Select(a => a.UserId),
            Does.Contain(InitialAcademicData.PetarId));
    }

}

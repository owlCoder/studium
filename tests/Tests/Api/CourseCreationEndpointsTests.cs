using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.Users;
using Domain.Users;
using Infrastructure.Identity;
using Infrastructure.Users;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NUnit.Framework;

namespace Tests.Api;

[TestFixture]
[NonParallelizable]
public sealed class CourseCreationEndpointsTests
{
    private string _folder = string.Empty;
    private string _coursesFile = string.Empty;
    private string _identityFile = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _folder = Path.Combine(
            Path.GetTempPath(),
            "studium-kreiranje-predmeta-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_folder);

        _coursesFile = Path.Combine(
            _folder,
            "predmeti.json");

        _identityFile = Path.Combine(
            _folder,
            "identitet.json");
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static User ActiveUser(UserRole role)
    {
        var user = User.Create(
            Guid.NewGuid(),
            "Test",
            "Korisnik",
            $"test.{Guid.NewGuid():N}",
            role).Value!;

        user.Activate(
            new DateTimeOffset(
                2026,
                12,
                10,
                1,
                0,
                0,
                TimeSpan.Zero));

        return user;
    }

    private WebApplicationFactory<Program> CreateFactory(
        params User[] users)
    {
        var repository = new InMemoryUserRepository(users);

        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");

                builder.UseSetting(
                    "Courses:JsonFilePath",
                    _coursesFile);

                builder.UseSetting(
                    "Identity:JsonFilePath",
                    _identityFile);

                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IUserRepository>();

                    services.AddSingleton<IUserRepository>(
                        repository);
                });
            });
    }

    private static HttpClient ClientFor(
        WebApplicationFactory<Program> factory,
        User user)
    {
        var token = Guid.NewGuid().ToString("N");

        var registered = factory.Services
            .GetRequiredService<JsonSessionReader>()
            .Register(token, user.Id);

        Assert.That(registered.IsSuccess, Is.True);

        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    [Test]
    public async Task WithoutSession_Returns401()
    {
        var admin = ActiveUser(UserRole.Administrator);

        using var factory = CreateFactory(admin);

        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/courses",
            new
            {
                Code = "NEW-ERS",
                Name = "Novi predmet",
                Description = "Opis"
            });

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task AsStudent_Returns403()
    {
        var student = ActiveUser(UserRole.Student);

        using var factory = CreateFactory(student);

        using var client = ClientFor(factory, student);

        using var response = await client.PostAsJsonAsync(
            "/courses",
            new
            {
                Code = "NEW-ERS",
                Name = "Novi predmet",
                Description = "Opis"
            });

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task AsAdmin_CreatesCourseAndCanFindItInCatalog()
    {
        var admin = ActiveUser(UserRole.Administrator);

        using var factory = CreateFactory(admin);

        using var client = ClientFor(factory, admin);

        using var createResponse = await client.PostAsJsonAsync(
            "/courses",
            new
            {
                Code = "NEW-ERS",
                Name = "Novi predmet",
                Description = "Opis novog predmeta"
            });

        Assert.That(
            createResponse.StatusCode,
            Is.EqualTo(HttpStatusCode.Created));

        if (createResponse.Headers.Location is null)
        {
            Assert.Fail("Odgovor nema Location zaglavlje.");
            return;
        }

        Assert.That(
            createResponse.Headers.Location.ToString(),
            Does.Contain("/courses/"));

        using var searchResponse = await client.GetAsync(
            "/courses?query=NEW-ERS");

        Assert.That(
            searchResponse.StatusCode,
            Is.EqualTo(HttpStatusCode.OK));

        var content =
            await searchResponse.Content.ReadAsStringAsync();

        Assert.That(content, Does.Contain("NEW-ERS"));
    }

    [Test]
    public async Task AsAdmin_InvalidData_Returns400()
    {
        var admin = ActiveUser(UserRole.Administrator);

        using var factory = CreateFactory(admin);

        using var client = ClientFor(factory, admin);

        using var response = await client.PostAsJsonAsync(
            "/courses",
            new
            {
                Code = " ",
                Name = "Novi predmet",
                Description = "Opis"
            });

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task AsAdmin_DuplicateCode_Returns409()
    {
        var admin = ActiveUser(UserRole.Administrator);

        using var factory = CreateFactory(admin);

        using var client = ClientFor(factory, admin);

        var request = new
        {
            Code = "NEW-ERS",
            Name = "Novi predmet",
            Description = "Opis"
        };

        using var firstResponse = await client.PostAsJsonAsync(
            "/courses",
            request);

        Assert.That(
            firstResponse.StatusCode,
            Is.EqualTo(HttpStatusCode.Created));

        using var secondResponse = await client.PostAsJsonAsync(
            "/courses",
            request);

        Assert.That(
            secondResponse.StatusCode,
            Is.EqualTo(HttpStatusCode.Conflict));
    }
}

using System;
using System.Net;
using System.Net.Http.Headers;
using System.Threading.Tasks;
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
public sealed class DeactivateUserEndpointTests
{
    private static User NewUser(
        string username,
        UserRole role = UserRole.Student)
    {
        return new User(
            Guid.NewGuid(),
            "Ime",
            "Prezime",
            username,
            role);
    }

    private static WebApplicationFactory<Program> CreateFactory(
        params User[] users)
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

    private static HttpClient ClientFor(
        WebApplicationFactory<Program> factory,
        Guid userId)
    {
        var token = Guid.NewGuid().ToString("N");

        factory.Services
            .GetRequiredService<InMemorySessionReader>()
            .Register(token, userId);

        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    [Test]
    public async Task PutDeactivate_WithoutSession_Returns401()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var student = NewUser("student");

        using var factory = CreateFactory(admin, student);
        using var client = factory.CreateClient();

        using var response = await client.PutAsync(
            $"/users/{student.Id}/deactivate",
            content: null);

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task PutDeactivate_AsStudent_Returns403()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var student = NewUser("student");

        using var factory = CreateFactory(admin, student);
        using var client = ClientFor(factory, student.Id);

        using var response = await client.PutAsync(
            $"/users/{admin.Id}/deactivate",
            content: null);

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task PutDeactivate_AsAdmin_Returns204()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var student = NewUser("student");

        using var factory = CreateFactory(admin, student);
        using var client = ClientFor(factory, admin.Id);

        using var response = await client.PutAsync(
            $"/users/{student.Id}/deactivate",
            content: null);

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.NoContent));
    }

    [Test]
    public async Task PutDeactivate_LastActiveAdmin_Returns409()
    {
        var admin = NewUser("admin", UserRole.Administrator);

        using var factory = CreateFactory(admin);
        using var client = ClientFor(factory, admin.Id);

        using var response = await client.PutAsync(
            $"/users/{admin.Id}/deactivate",
            content: null);

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task PutDeactivate_UnknownTarget_Returns404()
    {
        var admin = NewUser("admin", UserRole.Administrator);

        using var factory = CreateFactory(admin);
        using var client = ClientFor(factory, admin.Id);

        using var response = await client.PutAsync(
            $"/users/{Guid.NewGuid()}/deactivate",
            content: null);

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task PutDeactivate_AlreadyInactiveTarget_Returns409()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var student = NewUser("student");

        student.TryDeactivate();

        using var factory = CreateFactory(admin, student);
        using var client = ClientFor(factory, admin.Id);

        using var response = await client.PutAsync(
            $"/users/{student.Id}/deactivate",
            content: null);

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task PutDeactivate_RevokesAccessOnNextRequest()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var student = NewUser("student");

        using var factory = CreateFactory(admin, student);

        using var adminClient = ClientFor(factory, admin.Id);
        using var studentClient = ClientFor(factory, student.Id);

        using var beforeDeactivation =
            await studentClient.GetAsync("/api/ja");

        using var deactivationResponse =
            await adminClient.PutAsync(
                $"/users/{student.Id}/deactivate",
                content: null);

        using var afterDeactivation =
            await studentClient.GetAsync("/api/ja");

        Assert.Multiple(() =>
        {
            Assert.That(
                beforeDeactivation.StatusCode,
                Is.EqualTo(HttpStatusCode.OK));

            Assert.That(
                deactivationResponse.StatusCode,
                Is.EqualTo(HttpStatusCode.NoContent));

            Assert.That(
                afterDeactivation.StatusCode,
                Is.EqualTo(HttpStatusCode.Unauthorized));
        });
    }
}
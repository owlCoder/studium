using System.Net;
using System.Net.Http.Json;
using Application.Users;
using Domain.Users;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using static Tests.Courses.Access.CatalogAccessFixture;

namespace Tests.Courses.Access;

/// <summary>Student (ni neprijavljen korisnik) ne pravi administratorski nalog.</summary>
[TestFixture]
public sealed class CreatePrivilegedAccountTests
{
    private const string Username = "test.novi";

    private static Task<HttpResponseMessage> CreateAccount(HttpClient client, UserRole role) =>
        client.PostAsJsonAsync("/users", new
        {
            firstName = "Test",
            lastName = "Nalog",
            username = Username,
            role
        });

    private static Task<User?> FindSaved(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory) =>
        factory.Services.GetRequiredService<IUserRepository>().GetByUsernameAsync(Username);

    [TestCase(UserRole.Administrator)]
    [TestCase(UserRole.Nastavnik)]
    [TestCase(UserRole.Asistent)]
    public async Task PrivilegedAccount_Returns401_WithoutSession_AndIsNotSaved(UserRole role)
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await CreateAccount(client, role);
        var saved = await FindSaved(factory);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(saved, Is.Null);
        });
    }

    [Test]
    public async Task PrivilegedAccount_Returns403_ForStudent_AndIsNotSaved()
    {
        var student = NewUser(UserRole.Student);
        using var factory = CreateFactory(student);
        using var client = ClientFor(factory, student);

        using var response = await CreateAccount(client, UserRole.Administrator);
        var saved = await FindSaved(factory);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(saved, Is.Null);
        });
    }

    [Test]
    public async Task AccountWithoutRole_Returns401_WithoutSession()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/users", new
        {
            firstName = "Test",
            lastName = "Nalog",
            username = Username
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task PrivilegedAccount_IsCreated_ByAdministrator()
    {
        var admin = NewUser(UserRole.Administrator);
        using var factory = CreateFactory(admin);
        using var client = ClientFor(factory, admin);

        using var response = await CreateAccount(client, UserRole.Administrator);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }

    [Test]
    public async Task StudentAccount_IsStillCreated_WithoutSession()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await CreateAccount(client, UserRole.Student);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }
}

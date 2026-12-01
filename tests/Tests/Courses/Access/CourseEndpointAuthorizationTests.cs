using System.Net;
using System.Net.Http.Json;
using Domain.Users;
using NUnit.Framework;
using static Tests.Courses.Access.CatalogAccessFixture;

namespace Tests.Courses.Access;

/// <summary>ST-003: zaštita endpointa kataloga predmeta.</summary>
[TestFixture]
public sealed class CourseEndpointAuthorizationTests
{
    private static readonly string[] Operations = ["search", "get", "update"];

    private static Task<HttpResponseMessage> Call(HttpClient client, string operation) =>
        operation switch
        {
            "search" => client.GetAsync("/courses"),
            "get" => client.GetAsync($"/courses/{Guid.NewGuid()}"),
            _ => client.PutAsJsonAsync($"/courses/{Guid.NewGuid()}", new
            {
                code = "TEST",
                name = "Test predmet",
                description = "Opis"
            })
        };

    [TestCaseSource(nameof(Operations))]
    public async Task CatalogEndpoint_Returns401_WithoutSession(string operation)
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await Call(client, operation);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [TestCaseSource(nameof(Operations))]
    public async Task CatalogEndpoint_Returns401_WhenIdentityComesOnlyFromRequestHeader(string operation)
    {
        var admin = NewUser(UserRole.Administrator);
        using var factory = CreateFactory(admin);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Demo-UserId", admin.Id.ToString());

        using var response = await Call(client, operation);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [TestCaseSource(nameof(Operations))]
    public async Task CatalogEndpoint_Returns401_OnFirstRequestAfterAdminIsDeactivated(string operation)
    {
        var admin = NewUser(UserRole.Administrator);
        using var factory = CreateFactory(admin);
        using var client = ClientFor(factory, admin);

        using var before = await Call(client, operation);
        admin.TryDeactivate();
        using var after = await Call(client, operation);

        Assert.Multiple(() =>
        {
            Assert.That(before.StatusCode, Is.Not.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(after.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        });
    }

    [TestCaseSource(nameof(Operations))]
    public async Task CatalogEndpoint_Returns401_WhenAccountIsNotActivated(string operation)
    {
        var admin = NewUser(UserRole.Administrator, activated: false);
        using var factory = CreateFactory(admin);
        using var client = ClientFor(factory, admin);

        using var response = await Call(client, operation);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task CatalogEndpoints_Return403_ForEveryNonAdministratorRole(
        [Values(UserRole.Student, UserRole.Nastavnik, UserRole.Asistent)] UserRole role,
        [ValueSource(nameof(Operations))] string operation)
    {
        var user = NewUser(role);
        using var factory = CreateFactory(user);
        using var client = ClientFor(factory, user);

        using var response = await Call(client, operation);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    // Za "get" i "update" predmet ne postoji: 404 znači da je zahtev prošao proveru.
    [TestCase("search", HttpStatusCode.OK)]
    [TestCase("get", HttpStatusCode.NotFound)]
    [TestCase("update", HttpStatusCode.NotFound)]
    public async Task CatalogEndpoint_PassesAuthorization_ForAdministrator(
        string operation, HttpStatusCode expected)
    {
        var admin = NewUser(UserRole.Administrator);
        using var factory = CreateFactory(admin);
        using var client = ClientFor(factory, admin);

        using var response = await Call(client, operation);

        Assert.That(response.StatusCode, Is.EqualTo(expected));
    }
}

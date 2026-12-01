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
    private static Task<HttpResponseMessage> UpdateCourse(HttpClient client) =>
        client.PutAsJsonAsync($"/courses/{Guid.NewGuid()}", new
        {
            code = "TEST",
            name = "Test predmet",
            description = "Opis"
        });

    [Test]
    public async Task UpdateCourse_Returns401_WithoutSession()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await UpdateCourse(client);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task UpdateCourse_Returns401_WhenIdentityComesOnlyFromRequestHeader()
    {
        var admin = NewUser(UserRole.Administrator);
        using var factory = CreateFactory(admin);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Demo-UserId", admin.Id.ToString());

        using var response = await UpdateCourse(client);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task UpdateCourse_Returns401_OnFirstRequestAfterAdminIsDeactivated()
    {
        var admin = NewUser(UserRole.Administrator);
        using var factory = CreateFactory(admin);
        using var client = ClientFor(factory, admin);

        using var before = await UpdateCourse(client);
        admin.TryDeactivate();
        using var after = await UpdateCourse(client);

        Assert.Multiple(() =>
        {
            Assert.That(before.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(after.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        });
    }

    [Test]
    public async Task UpdateCourse_Returns401_WhenAccountIsNotActivated()
    {
        var admin = NewUser(UserRole.Administrator, activated: false);
        using var factory = CreateFactory(admin);
        using var client = ClientFor(factory, admin);

        using var response = await UpdateCourse(client);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Nastavnik)]
    [TestCase(UserRole.Asistent)]
    public async Task UpdateCourse_Returns403_ForNonAdministrator(UserRole role)
    {
        var user = NewUser(role);
        using var factory = CreateFactory(user);
        using var client = ClientFor(factory, user);

        using var response = await UpdateCourse(client);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task UpdateCourse_PassesAuthorization_ForAdministrator()
    {
        var admin = NewUser(UserRole.Administrator);
        using var factory = CreateFactory(admin);
        using var client = ClientFor(factory, admin);

        using var response = await UpdateCourse(client);

        // Predmet ne postoji: zahtev je prošao proveru i stigao do slučaja upotrebe.
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}

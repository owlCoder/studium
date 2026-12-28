using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;

namespace Tests.Api;

/// <summary>
/// US-8.7: stranica forme za obaveštenja stiže iz wwwroot sa poljima, dugmadima i potvrdom povlačenja.
/// Ponašanje forme proveravaju JS testovi (tests/Web/announcement-form.test.mjs).
/// </summary>
[TestFixture]
public sealed class AnnouncementFormPageTests
{
    [Test]
    public async Task Stranica_ImaPoljaDugmadIPotvrduPovlacenja()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/obavestenje.html");
        var html = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That($"{response.Headers.CacheControl}", Is.EqualTo("no-cache"));
        foreach (var id in new[] { "announcement-title", "announcement-body", "announcement-title-error",
            "announcement-body-error", "announcement-save", "announcement-publish", "announcement-confirm" })
        {
            Assert.That(html, Does.Contain($"id=\"{id}\""), id);
        }
    }
}

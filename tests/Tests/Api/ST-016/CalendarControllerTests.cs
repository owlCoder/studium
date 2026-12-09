using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Studium.Application.ST016.DTOs;
using Studium.Domain.ST016.Enums;
using Studium.Domain.ST016.Repositories;
using Studium.Domain.ST016.ValueObjects;

namespace Studium.Tests.Api.ST016;

[TestFixture]
public class CalendarControllerTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private Mock<ICalendarReadRepository> _mockRepo = null!;

    [SetUp]
    public void SetUp()
    {
        _mockRepo = new Mock<ICalendarReadRepository>();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ICalendarReadRepository>();
                services.AddSingleton(_mockRepo.Object);

                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
            });
        });
    }

    [TearDown]
    public void TearDown()
    {
        _factory.Dispose();
    }

    [Test]
    public async Task GetMonthlyCalendar_AnonimniZahtev_Vraca401Unauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/calendar?godina=2026&mesec=11");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        _mockRepo.Verify(r => r.GetMonthlyEventsAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task GetMonthlyCalendar_NeispravanMesec_Vraca400BadRequest()
    {
        var korisnikId = Guid.NewGuid();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.SchemeName, korisnikId.ToString());

        var response = await client.GetAsync("/api/calendar?godina=2026&mesec=13");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task GetMonthlyCalendar_PrijavljenKorisnik_Vraca200OkIDogadjajeZaNjegovId()
    {
        var korisnikId = Guid.NewGuid();
        var ocekivaniDogadjaji = new List<CalendarEvent>
        {
            new(Guid.NewGuid(), "Projekat ST-016", new DateTime(2026, 11, 15), VrstaAktivnosti.Zadatak, "/zadaci/1")
        };

        _mockRepo.Setup(r => r.GetMonthlyEventsAsync(korisnikId, 2026, 11, It.IsAny<CancellationToken>()))
                 .ReturnsAsync(ocekivaniDogadjaji);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.SchemeName, korisnikId.ToString());

        var response = await client.GetAsync("/api/calendar?godina=2026&mesec=11");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var result = await response.Content.ReadFromJsonAsync<List<CalendarEventDto>>();
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Count, Is.EqualTo(1));
        Assert.That(result[0].Naziv, Is.EqualTo("Projekat ST-016"));
    }

    private sealed class TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string SchemeName = "TestScheme";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("Authorization", out var authHeader))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var headerValue = authHeader.ToString();
            if (!headerValue.StartsWith($"{SchemeName} ", StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(AuthenticateResult.Fail("Neispravna šema."));
            }

            var userId = headerValue[$"{SchemeName} ".Length..].Trim();
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId)
            };
            var identity = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Api.TeachingSessions;
using Domain.TeachingSessions;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Neispravno telo zahteva za termin ili prisustvo daje 400 ili 415 sa porukom na srpskom,
/// a ne tehnički ispis izuzetka (ST-031, ST-032). Ništa se ne čuva.
/// </summary>
[TestFixture]
public sealed class TeachingRequestBodyApiTests
{
    private const string Json = "application/json";

    private static StringContent Body(string text, string mediaType = Json) =>
        new(text, Encoding.UTF8, mediaType);

    private static async Task AssertRejected(HttpResponseMessage response, HttpStatusCode status, string message)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(status));
        Assert.That(await TeachingApi.DetailOf(response), Is.EqualTo(message));
        Assert.That(text, Does.Not.Contain("Exception"));
    }

    [TestCase("{ \"kind\": \"Vežbe\", ")]
    [TestCase("{ \"kind\": \"Vežbe\", \"startsAt\": \"sutra\" }")]
    [TestCase("{ \"kind\": \"Vežbe\", \"offeringId\": \"nije-guid\" }")]
    [TestCase("{ \"kind\": 5 }")]
    [TestCase("[]")]
    public async Task CreateSession_WithBrokenJson_Is400WithMessage(string json)
    {
        using var api = new TeachingApi();
        using var client = api.SignedIn();

        var response = await client.PostAsync("/sessions", Body(json));

        await AssertRejected(response, HttpStatusCode.BadRequest, TeachingRequestBody.InvalidJsonMessage);
    }

    [TestCase("")]
    [TestCase("null")]
    public async Task CreateSession_WithoutBody_Is400WithMessage(string json)
    {
        using var api = new TeachingApi();
        using var client = api.SignedIn();

        var response = await client.PostAsync("/sessions", Body(json));

        await AssertRejected(response, HttpStatusCode.BadRequest, TeachingRequestBody.MissingMessage);
    }

    [Test]
    public async Task CreateSession_WithTextBody_Is415WithMessage()
    {
        using var api = new TeachingApi();
        using var client = api.SignedIn();

        var response = await client.PostAsync("/sessions", Body("Vežbe u 10", "text/plain"));

        await AssertRejected(response, HttpStatusCode.UnsupportedMediaType, TeachingRequestBody.NotJsonMessage);
    }

    [Test]
    public async Task CreateSession_WithoutSignIn_IsStill401()
    {
        using var api = new TeachingApi();
        using var client = api.Anonymous();

        var response = await client.PostAsync("/sessions", Body("{ pokvaren"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [TestCase("{ \"state\": ")]
    [TestCase("{ \"state\": [1, 2] }")]
    public async Task RecordAttendance_WithBrokenJson_Is400_AndNothingIsSaved(string json)
    {
        using var api = new TeachingApi();
        var offering = Guid.NewGuid();
        var group = Guid.NewGuid();
        var student = Guid.NewGuid();
        api.Eligibility.Add(offering, group, student);
        var session = await api.AddSessionAsync(offering, group, new DateTime(2026, 11, 7, 10, 0, 0), SessionState.Odrzan);
        using var client = api.SignedIn();

        var response = await client.PutAsync($"/sessions/{session.Id}/attendance/{student}", Body(json));

        await AssertRejected(response, HttpStatusCode.BadRequest, TeachingRequestBody.InvalidJsonMessage);
        var saved = await api.Attendance.GetAsync(session.Id);
        Assert.That(saved?.Records ?? [], Is.Empty);
    }

    /// <summary>
    /// U okruženju Development .NET bi neuspelo čitanje tela prikazao kao stranicu izuzetka;
    /// zato se ovde proverava baš to okruženje.
    /// </summary>
    [Test]
    public async Task InDevelopment_BrokenJson_IsStillPlain400WithMessage()
    {
        var directory = Path.Combine(Path.GetTempPath(), "studium-tests", Guid.NewGuid().ToString("N"));
        try
        {
            using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
                .UseEnvironment("Development")
                .UseSetting("TeachingSessions:JsonDataDirectory", directory)
                .UseSetting("Logging:EventLog:LogLevel:Default", "None"));
            var token = "test-" + Guid.NewGuid().ToString("N");
            var teacher = Guid.NewGuid();
            app.Services.GetRequiredService<InMemorySessionReader>().Register(token, teacher);
            app.Services.GetRequiredService<InMemoryAccountStatusReader>().Activate(teacher);
            using var client = app.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.PostAsync("/sessions", Body("{ \"kind\": \"Vežbe\", "));

            await AssertRejected(response, HttpStatusCode.BadRequest, TeachingRequestBody.InvalidJsonMessage);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }
}

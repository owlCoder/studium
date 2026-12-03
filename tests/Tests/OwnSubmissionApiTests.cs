using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;
using Api.Authentication;
using Application.Submissions;
using ConsoleUi.Scenarios;
using Infrastructure.Demo;
using Infrastructure.Identity;
using Infrastructure.Users;
using Domain.Submissions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests;

[TestFixture]
public sealed class OwnSubmissionApiTests
{
    private static string Url => $"/api/assignments/{SubmissionDemoData.AssignmentId}/submissions/me";

    [Test]
    public async Task Get_ReturnsOnlyOwnSubmissionDetails()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        LoginAs(client, SubmissionDemoData.StudentId);
        var created = SubmissionDemoData.CreateSubmission();
        Assert.That(created.IsSuccess, Is.True);
        var submission = created.Value!;
        var saved = await factory.Services.GetRequiredService<ISubmissionRepository>().AddAsync(submission);
        Assert.That(saved.IsSuccess, Is.True);

        using var response = await client.GetAsync(Url);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var attachment = body.GetProperty("attachments").EnumerateArray().Single();
        Assert.Multiple(() =>
        {
            Assert.That(body.GetProperty("text").GetString(), Is.EqualTo(submission.Text));
            Assert.That(body.GetProperty("submittedAt").GetDateTimeOffset().EqualsExact(submission.SubmittedAt), Is.True);
            Assert.That(attachment.GetProperty("fileName").GetString(), Is.EqualTo("primer.pdf"));
            Assert.That(attachment.GetProperty("fileType").GetString(), Is.EqualTo("application/pdf"));
            Assert.That(attachment.GetProperty("size").GetInt64(), Is.EqualTo(2048));
            Assert.That(body.TryGetProperty("studentId", out _), Is.False);
        });
    }

    [Test]
    public async Task Get_ReturnsNotFoundWhenOwnSubmissionDoesNotExist()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        LoginAs(client, SubmissionDemoData.StudentId);

        using var response = await client.GetAsync(Url);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.That(body.GetProperty("message").GetString(), Is.EqualTo("Nemaš predaju za ovaj zadatak."));
    }

    [Test]
    public async Task Get_QueryCannotSelectAnotherStudentsSubmission()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        LoginAs(client, DemoData.DemoStudentId);
        var created = SubmissionDemoData.CreateSubmission();
        Assert.That(created.IsSuccess, Is.True);
        var saved = await factory.Services.GetRequiredService<ISubmissionRepository>().AddAsync(created.Value);
        Assert.That(saved.IsSuccess, Is.True);

        using var response = await client.GetAsync($"{Url}?studentId={SubmissionDemoData.StudentId}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Get_RequiresAuthentication()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(Url);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Get_DemoTeacherCannotReadSubmissionEvenWithMatchingId()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        LoginAs(client, DemoData.ErsTeacherId);
        await StoreSubmissionAsync(factory, DemoData.ErsTeacherId);

        using var response = await client.GetAsync(Url);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [TestCase(true, HttpStatusCode.OK)]
    [TestCase(false, HttpStatusCode.Unauthorized)]
    public async Task Get_SessionRequiresStudentRoleEvenWhenSubmissionMatches(
        bool isStudent, HttpStatusCode expectedStatus)
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var userId = isStudent ? DemoUsers.StudentId : DemoUsers.AdminId;
        var session = Guid.NewGuid().ToString("N");
        factory.Services.GetRequiredService<InMemoryAccountStatusReader>().Activate(userId);
        factory.Services.GetRequiredService<InMemorySessionReader>().Register(session, userId);
        client.DefaultRequestHeaders.Authorization = new("Bearer", session);
        await StoreSubmissionAsync(factory, userId);

        using var response = await client.GetAsync(Url);

        Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
    }

    [TestCase("Development", HttpStatusCode.OK)]
    [TestCase("KT1", HttpStatusCode.Unauthorized)]
    [TestCase("Production", HttpStatusCode.Unauthorized)]
    public async Task Get_DemoStudentSessionIsAcceptedOnlyInDevelopment(
        string environment, HttpStatusCode expectedStatus)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseEnvironment(environment));
        using var client = factory.CreateClient();
        var session = DemoSession.StartForDemoStudent(
            factory.Services.GetRequiredService<InMemorySessionReader>(),
            factory.Services.GetRequiredService<InMemoryAccountStatusReader>());
        client.DefaultRequestHeaders.Authorization = new("Bearer", session);
        await StoreSubmissionAsync(factory, DemoData.DemoStudentId);

        using var response = await client.GetAsync(Url);

        Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
        if (expectedStatus == HttpStatusCode.OK)
        {
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.That(body.GetProperty("text").GetString(), Is.EqualTo("Moj rad"));
        }
    }

    private static async Task StoreSubmissionAsync(WebApplicationFactory<Program> factory, Guid studentId)
    {
        var submission = Submission.Create(Guid.NewGuid(), SubmissionDemoData.AssignmentId,
            studentId, "Moj rad", null, DateTimeOffset.UtcNow);
        Assert.That(submission.IsSuccess, Is.True);
        var saved = await factory.Services.GetRequiredService<ISubmissionRepository>().AddAsync(submission.Value);
        Assert.That(saved.IsSuccess, Is.True);
    }

    [TestCase("nije-guid")]
    [TestCase("00000000-0000-0000-0000-000000000000")]
    public async Task Get_RejectsInvalidAssignmentId(string assignmentId)
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        LoginAs(client, SubmissionDemoData.StudentId);

        using var response = await client.GetAsync($"/api/assignments/{assignmentId}/submissions/me");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Production_DisablesDemoAuthenticationAndDemoSeed()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseEnvironment("Production").UseSetting("DemoSubmissions", "true"));
        using var client = factory.CreateClient();
        LoginAs(client, SubmissionDemoData.StudentId);

        using var response = await client.GetAsync(Url);
        var result = await factory.Services.GetRequiredService<ISubmissionRepository>()
            .FindCurrentAsync(SubmissionDemoData.AssignmentId, SubmissionDemoData.StudentId);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(result, Is.Null);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Console_PrintsOwnSubmissionOrNotFound(bool seedDemoSubmission)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseEnvironment("Development").UseSetting("DemoSubmissions", seedDemoSubmission.ToString()));
        using var client = factory.CreateClient();
        using var input = new StringReader(SubmissionDemoData.AssignmentId.ToString());
        using var output = new StringWriter();

        await ViewOwnSubmissionScenario.RunAsync(client, input, output);

        var display = output.ToString();
        if (seedDemoSubmission)
        {
            Assert.That(display, Does.Contain("Primer predaje individualnog rada.")
                .And.Contain("primer.pdf (application/pdf, 2048 B)")
                .And.Contain("23.11.2026 12:00:00 +01:00"));
        }
        else
        {
            Assert.That(display, Does.Contain("Nemaš predaju za ovaj zadatak."));
        }
    }

    [TestCase(HttpStatusCode.BadRequest, "API je odbio zahtev za pregled predaje.")]
    [TestCase(HttpStatusCode.Unauthorized, "Demo prijava nije prihvaćena.")]
    [TestCase(HttpStatusCode.InternalServerError, "API je vratio HTTP 500.")]
    public async Task Console_ExplainsApiError(HttpStatusCode status, string message)
    {
        var output = await RunConsoleAsync(() => new HttpResponseMessage(status));
        Assert.That(output, Does.Contain(message));
    }

    [Test]
    public async Task Console_ExplainsUnavailableApi()
    {
        // Port je rezervisan, ali socket ne prihvata konekcije.
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        using var client = new HttpClient(new SocketsHttpHandler { UseProxy = false })
        {
            BaseAddress = new Uri($"http://{socket.LocalEndPoint}")
        };
        var output = await RunConsoleAsync(client);
        Assert.That(output, Does.Contain("Veza sa API-jem nije uspela."));
    }

    [Test]
    public async Task Console_ExplainsInvalidJson()
    {
        var output = await RunConsoleAsync(() => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{", System.Text.Encoding.UTF8, "application/json")
        });

        Assert.That(output, Does.Contain("Odgovor API-ja nije čitljiv."));
    }

    [Test]
    public async Task Console_ExplainsCanceledRequest()
    {
        using var client = new HttpClient(new CanceledRequestHandler())
        {
            BaseAddress = new Uri("http://localhost")
        };
        var output = await RunConsoleAsync(client);

        Assert.That(output, Does.Contain("Isteklo je vreme čekanja na API."));
    }

    private sealed class CanceledRequestHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromCanceled<HttpResponseMessage>(new CancellationToken(canceled: true));
    }

    private static async Task<string> RunConsoleAsync(Func<HttpResponseMessage> respond)
    {
        using var client = new HttpClient(new StubHttpHandler(respond))
        {
            BaseAddress = new Uri("http://localhost")
        };
        return await RunConsoleAsync(client);
    }

    private static async Task<string> RunConsoleAsync(HttpClient client)
    {
        using var input = new StringReader(SubmissionDemoData.AssignmentId.ToString());
        using var output = new StringWriter();
        await ViewOwnSubmissionScenario.RunAsync(client, input, output);
        return output.ToString();
    }

    private sealed class StubHttpHandler : HttpMessageHandler
    {
        private readonly Func<HttpResponseMessage> _respond;

        public StubHttpHandler(Func<HttpResponseMessage> respond)
        {
            _respond = respond;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_respond());
        }
    }

    private static void LoginAs(HttpClient client, Guid studentId)
    {
        client.DefaultRequestHeaders.Add(DemoAuthHandler.UserHeader, studentId.ToString());
    }
}

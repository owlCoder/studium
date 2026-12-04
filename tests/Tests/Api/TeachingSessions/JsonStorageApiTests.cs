using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Api.TeachingSessions;
using Application.Attendance;
using Application.TeachingSessions;
using Domain.TeachingSessions;
using Infrastructure.Attendance;
using Infrastructure.Identity;
using Infrastructure.TeachingSessions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Izbor skladišta kroz podešavanja i čuvanje termina posle restarta aplikacije (ST-031, ADR-0006).
/// </summary>
[TestFixture]
public sealed class JsonStorageApiTests
{
    private string _directory = null!;

    [SetUp]
    public void SetUp() =>
        _directory = Path.Combine(Path.GetTempPath(), "studium-tests", Guid.NewGuid().ToString("N"));

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private WebApplicationFactory<Program> App(bool json, bool seed) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            // Ovi testovi proveravaju skladište, ne pristup (TeachingAccessApiTests).
            builder.ConfigureTestServices(services =>
                services.AddSingleton<ITeachingStaffAccess>(FakeTeachingStaffAccess.AllowEveryone()));
            if (json)
                builder.UseSetting("TeachingSessions:JsonDataDirectory", _directory);
            if (seed)
                builder.UseSetting("TeachingSessions:SeedDemoData", "true");
        });

    private static HttpClient SignedIn(WebApplicationFactory<Program> app)
    {
        var token = "test-" + Guid.NewGuid().ToString("N");
        var teacher = Guid.NewGuid();
        app.Services.GetRequiredService<InMemorySessionReader>().Register(token, teacher);
        app.Services.GetRequiredService<InMemoryAccountStatusReader>().Activate(teacher);
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Test]
    public void WithoutSetting_StorageIsInMemory()
    {
        using var app = App(json: false, seed: false);

        Assert.That(app.Services.GetRequiredService<ISessionRepository>(), Is.InstanceOf<InMemorySessionRepository>());
        Assert.That(app.Services.GetRequiredService<IAttendanceRepository>(), Is.InstanceOf<InMemoryAttendanceRepository>());
    }

    [Test]
    public void WithJsonDirectory_StorageIsJson()
    {
        using var app = App(json: true, seed: false);

        Assert.That(app.Services.GetRequiredService<ISessionRepository>(), Is.InstanceOf<JsonSessionRepository>());
        Assert.That(app.Services.GetRequiredService<IAttendanceRepository>(), Is.InstanceOf<JsonAttendanceRepository>());
    }

    [Test]
    public async Task WithoutDemoData_DemoOfferingDoesNotExist()
    {
        using var app = App(json: false, seed: false);

        var offerings = app.Services.GetRequiredService<ICourseOfferingReader>();

        Assert.That(await offerings.OfferingExistsAsync(TeachingDemoData.ErsOfferingId), Is.False);
    }

    [Test]
    public async Task DemoData_GivesOfferingGroupsAndStudentsAtSessionTime()
    {
        using var app = App(json: false, seed: true);
        var offerings = app.Services.GetRequiredService<ICourseOfferingReader>();
        var eligibility = app.Services.GetRequiredService<IEligibilityProvider>();
        var beforeTransfer = TeachingDemoData.TransferAt.AddDays(-1);
        var afterTransfer = TeachingDemoData.TransferAt.AddDays(1);

        Assert.Multiple(async () =>
        {
            Assert.That(await offerings.GroupBelongsToOfferingAsync(TeachingDemoData.ErsOfferingId, TeachingDemoData.GroupV1), Is.True);
            Assert.That(await offerings.GroupBelongsToOfferingAsync(TeachingDemoData.ErsOfferingId, TeachingDemoData.GroupV2), Is.True);
            Assert.That(await eligibility.ListEligibleStudentIdsAsync(TeachingDemoData.ErsOfferingId, TeachingDemoData.GroupV1, beforeTransfer),
                Is.EquivalentTo(TeachingDemoData.V1Students.Append(TeachingDemoData.TransferredStudent)));
            Assert.That(await eligibility.ListEligibleStudentIdsAsync(TeachingDemoData.ErsOfferingId, TeachingDemoData.GroupV2, afterTransfer),
                Is.EquivalentTo(TeachingDemoData.V2Students.Append(TeachingDemoData.TransferredStudent)));
        });
    }

    [Test]
    public async Task SessionEnteredThroughApi_StaysAfterRestart()
    {
        Guid sessionId;
        using (var first = App(json: true, seed: true))
        {
            using var client = SignedIn(first);
            var response = await client.PostAsJsonAsync("/sessions", new
            {
                offeringId = TeachingDemoData.ErsOfferingId,
                groupId = TeachingDemoData.GroupV1,
                kind = "Vežbe",
                startsAt = new DateTime(2026, 11, 7, 10, 0, 0),
                endsAt = new DateTime(2026, 11, 7, 11, 30, 0),
                location = "Učionica 101"
            });
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), await response.Content.ReadAsStringAsync());
            sessionId = (await response.Content.ReadFromJsonAsync<SessionResponse>())!.Id;
        }

        using var second = App(json: true, seed: true);
        var loaded = await second.Services.GetRequiredService<ISessionRepository>().GetByIdAsync(sessionId);

        Assert.That(loaded, Is.Not.Null);
        Assert.That(loaded!.State, Is.EqualTo(SessionState.Planiran));
        Assert.That(File.Exists(Path.Combine(_directory, TeachingServiceCollectionExtensions.SessionsFileName)), Is.True);
    }
}

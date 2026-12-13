using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Api.TeachingSessions;
using Application.Attendance;
using Application.TeachingSessions;
using Domain.Attendance;
using Domain.TeachingSessions;
using Infrastructure.Attendance;
using Infrastructure.Identity;
using Infrastructure.TeachingSessions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Kvar skladišta kroz aplikaciju (ST-031, ST-032): umesto neobrađenog izuzetka
/// i odgovora 500, nastavnik dobija 503 sa porukom da zahtev nije sačuvan.
/// Kvar glumi Moq, jer prava skladišta na ispravnom disku ne pucaju.
/// </summary>
[TestFixture]
public sealed class StorageFailureApiTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid GroupId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly DateTime Start = new(2026, 11, 7, 10, 0, 0);

    private WebApplicationFactory<Program> _factory = null!;
    private Mock<ISessionRepository> _sessions = null!;
    private Mock<IAttendanceRepository> _attendance = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _sessions = new Mock<ISessionRepository>();
        _attendance = new Mock<IAttendanceRepository>();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Testing")
            .ConfigureTestServices(services =>
            {
                services.AddSingleton(_sessions.Object);
                services.AddSingleton(_attendance.Object);
                services.AddSingleton<ITeachingStaffAccess>(FakeTeachingStaffAccess.AllowEveryone());
            }));

        var services = _factory.Services;
        var token = "test-" + Guid.NewGuid().ToString("N");
        var teacherId = Guid.NewGuid();
        services.GetRequiredService<InMemorySessionReader>().Register(token, teacherId);
        services.GetRequiredService<InMemoryAccountStatusReader>().Activate(teacherId);
        services.GetRequiredService<InMemoryCourseOfferingReader>().AddGroup(OfferingId, GroupId);
        services.GetRequiredService<InMemoryEligibilityProvider>().Add(OfferingId, GroupId, StudentId);

        _client = _factory.CreateClient();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task CreateSession_WhenFileCannotBeWritten_IsServiceUnavailableWithMessage()
    {
        _sessions
            .Setup(r => r.AddAsync(It.IsAny<TeachingSession>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Disk je pun."));

        var response = await _client.PostAsJsonAsync("/sessions", new CreateSessionRequest(
            "Vežbe", OfferingId, GroupId, Start, Start.AddMinutes(90), "Učionica 101"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
        Assert.That(await TeachingApi.DetailOf(response), Is.EqualTo(StorageFailureFilter.Message));
    }

    [Test]
    public async Task RecordAttendance_WhenFolderIsReadOnly_IsServiceUnavailableWithMessage()
    {
        var session = HeldSession();
        _sessions
            .Setup(r => r.GetByIdAsync(session.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);
        _attendance
            .Setup(r => r.GetOrCreateAsync(session.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SessionAttendance(session.Id));
        _attendance
            .Setup(r => r.SaveAsync(It.IsAny<SessionAttendance>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("Pristup folderu je odbijen."));

        var response = await _client.PutAsJsonAsync(
            $"/sessions/{session.Id}/attendance/{StudentId}",
            new RecordAttendanceRequest("Prisutan", null));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
        Assert.That(await TeachingApi.DetailOf(response), Is.EqualTo(StorageFailureFilter.Message));
    }

    [Test]
    public async Task SessionsForDay_WhenFileCannotBeRead_IsServiceUnavailable()
    {
        _sessions
            .Setup(r => r.ListByOfferingAndDateAsync(
                OfferingId, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Fajl je zaključan."));

        var response = await _client.GetAsync($"/offerings/{OfferingId}/sessions?date=2026-11-07");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
    }

    [Test]
    public async Task OtherRejections_AreNotTurnedIntoServiceUnavailable()
    {
        // Granica: filter hvata samo kvar skladišta; poslovna odbijanja ostaju 400/404/409.
        _sessions
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TeachingSession?)null);

        var response = await _client.PostAsync($"/sessions/{Guid.NewGuid()}/held", null);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    private static TeachingSession HeldSession()
    {
        var session = new TeachingSession(
            Guid.NewGuid(), "Vežbe", OfferingId, GroupId, Start, Start.AddMinutes(90), "Učionica 101");
        session.MarkHeld();
        return session;
    }
}

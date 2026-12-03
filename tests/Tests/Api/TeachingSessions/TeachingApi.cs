using System.Net.Http.Headers;
using System.Text.Json;
using Application.Attendance;
using Application.TeachingSessions;
using Domain.TeachingSessions;
using Infrastructure.Attendance;
using Infrastructure.Identity;
using Infrastructure.TeachingSessions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Tests.Api.TeachingSessions;

/// <summary>
/// Zajednička priprema za HTTP testove termina (ST-031) i prisustva (ST-032).
/// Pokreće pravi Api pipeline, prijavljuje jednog nastavnika sintetičkim tokenom
/// i daje pristup memorijskim skladištima, da test može da pripremi podatke.
/// Svaki test pravi svoju instancu, pa testovi ne dele podatke.
/// </summary>
internal sealed class TeachingApi : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _token = "test-" + Guid.NewGuid().ToString("N");

    public TeachingApi()
    {
        // "Testing" kao i ostali HTTP testovi: bez demo podataka iz Development okruženja.
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));

        Services.GetRequiredService<InMemorySessionReader>().Register(_token, TeacherId);
        Services.GetRequiredService<InMemoryAccountStatusReader>().Activate(TeacherId);
    }

    /// <summary>Prijavljeni nastavnik.</summary>
    public Guid TeacherId { get; } = Guid.NewGuid();

    public IServiceProvider Services => _factory.Services;

    public InMemoryCourseOfferingReader Offerings =>
        Services.GetRequiredService<InMemoryCourseOfferingReader>();

    public InMemoryEligibilityProvider Eligibility =>
        Services.GetRequiredService<InMemoryEligibilityProvider>();

    public ISessionRepository Sessions => Services.GetRequiredService<ISessionRepository>();

    public IAttendanceRepository Attendance => Services.GetRequiredService<IAttendanceRepository>();

    /// <summary>Klijent sa tokenom prijavljenog nastavnika.</summary>
    public HttpClient SignedIn()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        return client;
    }

    /// <summary>Klijent bez prijave.</summary>
    public HttpClient Anonymous() => _factory.CreateClient();

    /// <summary>
    /// Sačuva termin direktno u skladište, u zadatom stanju, bez prolaska kroz API.
    /// </summary>
    public async Task<TeachingSession> AddSessionAsync(
        Guid offeringId,
        Guid? groupId,
        DateTime startsAt,
        SessionState state = SessionState.Planiran)
    {
        var session = new TeachingSession(
            Guid.NewGuid(), "Vežbe", offeringId, groupId,
            startsAt, startsAt.AddMinutes(90), "Učionica 101");

        if (state == SessionState.Odrzan)
            session.MarkHeld();
        else if (state == SessionState.Otkazan)
            session.Cancel();

        await Sessions.AddAsync(session);
        return session;
    }

    /// <summary>Poruka iz odgovora sa greškom (polje <c>detail</c>).</summary>
    public static async Task<string?> DetailOf(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.TryGetProperty("detail", out var detail) ? detail.GetString() : null;
    }

    public void Dispose() => _factory.Dispose();
}

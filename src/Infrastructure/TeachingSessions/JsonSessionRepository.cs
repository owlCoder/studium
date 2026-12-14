using Application.TeachingSessions;
using Domain.TeachingSessions;
using Infrastructure.Persistence;

namespace Infrastructure.TeachingSessions;

/// <summary>
/// Skladište termina u JSON fajlu (ST-031, ADR-0006). Termini se učitaju iz fajla pri prvoj
/// upotrebi, a posle svakog dodavanja ili izmene ceo spisak se ponovo upiše.
/// Kao i memorijsko skladište, registruje se kao Singleton, pa svaki pristup ide kroz isti lock.
/// </summary>
/// <remarks>
/// Neispravan fajl se prijavljuje izuzetkom pri svakoj upotrebi i nikad se ne prepisuje,
/// da se podaci ne bi izgubili. Učitavanje se ne radi u konstruktoru, pa grešku dobija
/// zahtev koji je pročitao fajl (kao 503), a ne cela aplikacija; kada se fajl popravi,
/// sledeći zahtev ga učita bez ponovnog pokretanja.
/// </remarks>
public sealed class JsonSessionRepository : ISessionRepository
{
    private readonly object _gate = new();
    private readonly string _path;
    private List<TeachingSession>? _loaded;

    public JsonSessionRepository(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Putanja fajla je obavezna.", nameof(path));

        _path = path;
    }

    /// <summary>Termini iz fajla; poziva se samo unutar lock-a.</summary>
    private List<TeachingSession> Sessions =>
        _loaded ??= JsonFile.Read(_path, new List<StoredSession>())
            .Select(ToDomain)
            .ToList();

    public Task AddAsync(
        TeachingSession session,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            Sessions.Add(session);
            try
            {
                Persist();
            }
            catch
            {
                // Termin koji nije upisan u fajl ne sme da ostane ni u memoriji.
                Sessions.Remove(session);
                throw;
            }
        }
        return Task.CompletedTask;
    }

    public Task<TeachingSession?> GetByIdAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(Sessions.FirstOrDefault(s => s.Id == sessionId));
        }
    }

    public Task UpdateAsync(
        TeachingSession session,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var index = Sessions.FindIndex(s => s.Id == session.Id);
            if (index < 0)
                throw new InvalidOperationException("Termin ne postoji.");
            Sessions[index] = session;
            try
            {
                Persist();
            }
            catch
            {
                // Stanje je već promenjeno na objektu u memoriji. Ako upis ne uspe, memorija se
                // odbacuje i sledeći zahtev ponovo čita fajl, pa aplikacija ne prikazuje promenu
                // koja nije sačuvana.
                _loaded = null;
                throw;
            }
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<TeachingSession>> ListByOfferingAndDateAsync(
        Guid offeringId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var result = Sessions
                .Where(s => s.OfferingId == offeringId &&
                            DateOnly.FromDateTime(s.StartsAt) == date)
                .ToArray();
            return Task.FromResult<IReadOnlyList<TeachingSession>>(result);
        }
    }

    private void Persist() =>
        JsonFile.Write(_path, Sessions.Select(FromDomain).ToList());

    private static StoredSession FromDomain(TeachingSession s) =>
        new(s.Id, s.Kind, s.OfferingId, s.GroupId, s.StartsAt, s.EndsAt, s.Location, s.State);

    /// <summary>
    /// Termin nastaje kao Planiran, pa se stanje vraća istim prelazima kao u aplikaciji.
    /// Time i podaci iz fajla prolaze pravila domena.
    /// </summary>
    private static TeachingSession ToDomain(StoredSession s)
    {
        var session = new TeachingSession(
            s.Id, s.Kind, s.OfferingId, s.GroupId, s.StartsAt, s.EndsAt, s.Location);

        if (s.State == SessionState.Odrzan)
            session.MarkHeld();
        else if (s.State == SessionState.Otkazan)
            session.Cancel();

        return session;
    }

    private sealed record StoredSession(
        Guid Id,
        string Kind,
        Guid OfferingId,
        Guid? GroupId,
        DateTime StartsAt,
        DateTime EndsAt,
        string Location,
        SessionState State);
}

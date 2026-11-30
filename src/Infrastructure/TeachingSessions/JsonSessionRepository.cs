using Application.TeachingSessions;
using Domain.TeachingSessions;
using Infrastructure.Persistence;

namespace Infrastructure.TeachingSessions;

/// <summary>
/// Skladište termina u JSON fajlu (ST-031, ADR-0006). Termini se pri pokretanju
/// učitaju iz fajla, a posle svakog dodavanja ili izmene ceo spisak se ponovo upiše.
/// Kao i memorijsko skladište, registruje se kao Singleton, pa svaki pristup ide kroz isti lock.
/// </summary>
public sealed class JsonSessionRepository : ISessionRepository
{
    private readonly object _gate = new();
    private readonly string _path;
    private readonly List<TeachingSession> _sessions;

    public JsonSessionRepository(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Putanja fajla je obavezna.", nameof(path));

        _path = path;
        _sessions = JsonFile.Read(path, new List<StoredSession>())
            .Select(ToDomain)
            .ToList();
    }

    public Task AddAsync(
        TeachingSession session,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _sessions.Add(session);
            Persist();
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
            return Task.FromResult(_sessions.FirstOrDefault(s => s.Id == sessionId));
        }
    }

    public Task UpdateAsync(
        TeachingSession session,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var index = _sessions.FindIndex(s => s.Id == session.Id);
            if (index < 0)
                throw new InvalidOperationException("Termin ne postoji.");
            _sessions[index] = session;
            Persist();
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
            var result = _sessions
                .Where(s => s.OfferingId == offeringId &&
                            DateOnly.FromDateTime(s.StartsAt) == date)
                .ToArray();
            return Task.FromResult<IReadOnlyList<TeachingSession>>(result);
        }
    }

    private void Persist() =>
        JsonFile.Write(_path, _sessions.Select(FromDomain).ToList());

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

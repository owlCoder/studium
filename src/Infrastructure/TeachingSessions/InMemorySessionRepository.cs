using Application.TeachingSessions;
using Domain.TeachingSessions;
namespace Infrastructure.TeachingSessions;

/// <summary>
/// Memorijsko skladište termina (ST-031). U API-ju je registrovano kao Singleton,
/// pa ga istovremeno koriste svi zahtevi: svaki pristup listi ide kroz isti lock.
/// </summary>
public sealed class InMemorySessionRepository : ISessionRepository
{
    private readonly object _gate = new();
    private readonly List<TeachingSession> _sessions = new();

    public Task AddAsync(
        TeachingSession session,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _sessions.Add(session);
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
}

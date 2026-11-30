using System.Collections.Concurrent;
using Application.Attendance;
using Domain.Attendance;
using Infrastructure.Persistence;

namespace Infrastructure.Attendance;

/// <summary>
/// Skladište prisustva u JSON fajlu (ST-032, ADR-0006). Kao i memorijsko skladište,
/// drži jednu evidenciju po terminu, pa istovremeni unosi za isti termin menjaju isti
/// objekat. <see cref="SaveAsync"/> upisuje stanje svih evidencija u fajl.
/// </summary>
public sealed class JsonAttendanceRepository : IAttendanceRepository
{
    private readonly object _fileGate = new();
    private readonly string _path;
    private readonly ConcurrentDictionary<Guid, SessionAttendance> _bySession;

    public JsonAttendanceRepository(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Putanja fajla je obavezna.", nameof(path));

        _path = path;
        var stored = JsonFile.Read(path, new List<StoredAttendance>());
        _bySession = new ConcurrentDictionary<Guid, SessionAttendance>(
            stored.Select(a => KeyValuePair.Create(a.SessionId, ToDomain(a))));
    }

    public Task<SessionAttendance?> GetAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(
            _bySession.TryGetValue(sessionId, out var attendance) ? attendance : null);
    }

    public Task<SessionAttendance> GetOrCreateAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(
            _bySession.GetOrAdd(sessionId, id => new SessionAttendance(id)));
    }

    public Task SaveAsync(
        SessionAttendance attendance,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_fileGate)
        {
            _bySession[attendance.SessionId] = attendance;
            JsonFile.Write(_path, _bySession.Values
                .Where(a => a.Records.Count > 0)
                .Select(FromDomain)
                .ToList());
        }
        return Task.CompletedTask;
    }

    private static StoredAttendance FromDomain(SessionAttendance a) =>
        new(a.SessionId, a.Records
            .Select(r => new StoredRecord(r.Id, r.StudentId, r.State, r.ActorId, r.Note))
            .ToList());

    private static SessionAttendance ToDomain(StoredAttendance a) =>
        SessionAttendance.Restore(a.SessionId, a.Records.Select(r =>
            new AttendanceRecord(r.Id, a.SessionId, r.StudentId, r.State, r.ActorId, r.Note)));

    private sealed record StoredAttendance(Guid SessionId, List<StoredRecord> Records);

    private sealed record StoredRecord(
        Guid Id,
        Guid StudentId,
        AttendanceState State,
        Guid ActorId,
        string Note);
}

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
/// <remarks>
/// Fajl se učitava pri prvoj upotrebi, ne u konstruktoru: neispravan fajl se prijavljuje
/// izuzetkom zahtevu koji ga je čitao (kao 503), nikad se ne prepisuje, a kada se popravi,
/// sledeći zahtev ga učita bez ponovnog pokretanja.
/// </remarks>
public sealed class JsonAttendanceRepository : IAttendanceRepository
{
    private readonly object _fileGate = new();
    private readonly string _path;
    private ConcurrentDictionary<Guid, SessionAttendance>? _loaded;

    public JsonAttendanceRepository(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Putanja fajla je obavezna.", nameof(path));

        _path = path;
    }

    private ConcurrentDictionary<Guid, SessionAttendance> BySession
    {
        get
        {
            var loaded = Volatile.Read(ref _loaded);
            if (loaded is not null)
                return loaded;

            lock (_fileGate)
            {
                if (_loaded is null)
                {
                    var stored = JsonFile.Read(_path, new List<StoredAttendance>());
                    Volatile.Write(ref _loaded, new ConcurrentDictionary<Guid, SessionAttendance>(
                        stored.Select(a => KeyValuePair.Create(a.SessionId, ToDomain(a)))));
                }
                return _loaded!;
            }
        }
    }

    public Task<SessionAttendance?> GetAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(
            BySession.TryGetValue(sessionId, out var attendance) ? attendance : null);
    }

    public Task<SessionAttendance> GetOrCreateAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(
            BySession.GetOrAdd(sessionId, id => new SessionAttendance(id)));
    }

    public Task SaveAsync(
        SessionAttendance attendance,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_fileGate)
        {
            var bySession = BySession;
            bySession[attendance.SessionId] = attendance;
            try
            {
                JsonFile.Write(_path, bySession.Values
                    .Where(a => a.Records.Count > 0)
                    .Select(FromDomain)
                    .ToList());
            }
            catch
            {
                // Unos je već upisan u evidenciju u memoriji. Ako upis u fajl ne uspe, memorija
                // se odbacuje i sledeći zahtev ponovo čita fajl, pa se ne prikazuje nesačuvan unos.
                Volatile.Write(ref _loaded, null);
                throw;
            }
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

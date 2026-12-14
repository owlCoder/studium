namespace Domain.Attendance;

/// <summary>
/// Evidencija prisustva za jedan termin. Za par (student, termin) postoji tačno
/// jedan zapis; ponovljeni unos menja isti zapis, a student bez unosa je Neevidentiran.
/// Unosi su zaštićeni od istovremenih izmena, pa dva unosa u isto vreme
/// ne mogu napraviti dva zapisa za istog studenta.
/// </summary>
public sealed class SessionAttendance
{
    private readonly Guid _sessionId;
    private readonly Dictionary<Guid, AttendanceRecord> _records = new();
    private readonly object _gate = new();

    public SessionAttendance(Guid sessionId)
    {
        if (sessionId == Guid.Empty)
            throw new ArgumentException("Termin mora biti zadat.", nameof(sessionId));

        _sessionId = sessionId;
    }

    /// <summary>
    /// Vraća evidenciju iz sačuvanih zapisa (npr. iz JSON skladišta), sa istim
    /// identifikatorima zapisa. Odbija zapis drugog termina i dva zapisa za istog studenta.
    /// </summary>
    public static SessionAttendance Restore(Guid sessionId, IEnumerable<AttendanceRecord> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        var attendance = new SessionAttendance(sessionId);

        foreach (var record in records)
        {
            if (record.SessionId != sessionId)
                throw new ArgumentException(
                    "Zapis pripada drugom terminu.", nameof(records));
            if (!attendance._records.TryAdd(record.StudentId, record))
                throw new ArgumentException(
                    "Za istog studenta postoje dva zapisa.", nameof(records));
        }

        return attendance;
    }

    public Guid SessionId => _sessionId;

    public IReadOnlyList<AttendanceRecord> Records
    {
        get
        {
            lock (_gate)
                return _records.Values.ToArray();
        }
    }

    public AttendanceRecord Record(
        Guid studentId,
        AttendanceState state,
        Guid actorId,
        string? note = null)
    {
        lock (_gate)
        {
            if (_records.TryGetValue(studentId, out var existing))
            {
                existing.Record(state, actorId, note);
                return existing;
            }

            var record = new AttendanceRecord(
                Guid.NewGuid(), _sessionId, studentId, state, actorId, note);
            _records[studentId] = record;
            return record;
        }
    }

    public AttendanceState StateOf(Guid studentId)
    {
        lock (_gate)
        {
            return _records.TryGetValue(studentId, out var record)
                ? record.State
                : AttendanceState.Neevidentirano;
        }
    }
}

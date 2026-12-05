using Domain.Attendance;

namespace Api.TeachingSessions;

/// <summary>
/// Sačuvan zapis prisustva (ST-032): stanje, napomena i ko je uneo stanje.
/// </summary>
public sealed record AttendanceEntryResponse(
    Guid SessionId,
    Guid StudentId,
    string State,
    string Note,
    Guid RecordedBy)
{
    public static AttendanceEntryResponse From(AttendanceRecord record) => new(
        record.SessionId,
        record.StudentId,
        record.State.ToString(),
        record.Note,
        record.ActorId);
}

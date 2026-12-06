using Application.Attendance;

namespace Api.TeachingSessions;

/// <summary>
/// Spisak za prisustvo u odgovoru API-ja (ST-032): broj podobnih, unetih i
/// neevidentiranih, i stanje svakog studenta kao tekst (Prisutan, Odsutan, Neevidentirano).
/// </summary>
public sealed record AttendanceSheetResponse(
    Guid SessionId,
    int Eligible,
    int Entered,
    int Unrecorded,
    IReadOnlyList<StudentAttendanceResponse> Students)
{
    public static AttendanceSheetResponse From(AttendanceSheet sheet) => new(
        sheet.SessionId,
        sheet.EligibleCount,
        sheet.EnteredCount,
        sheet.UnrecordedCount,
        sheet.Students
            .Select(s => new StudentAttendanceResponse(s.StudentId, s.State.ToString()))
            .ToArray());
}

public sealed record StudentAttendanceResponse(Guid StudentId, string State);

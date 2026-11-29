using Application.Attendance;

namespace Api.TeachingSessions;

/// <summary>
/// Spisak za prisustvo (ST-032): podobni studenti održanog termina sa trenutnim
/// stanjem, uz broj unetih i neevidentiranih.
/// </summary>
/// <remarks>
/// 200: spisak; 401: bez prijave; 404: termin ne postoji;
/// 409: termin nije održan (Planiran ili Otkazan).
/// </remarks>
public static class AttendanceSheetEndpoints
{
    public static RouteGroupBuilder MapAttendanceSheet(this RouteGroupBuilder group)
    {
        group.MapGet("/sessions/{sessionId:guid}/attendance", GetAsync);
        return group;
    }

    private static async Task<IResult> GetAsync(
        Guid sessionId,
        GetAttendanceSheetHandler handler,
        CancellationToken cancellationToken)
    {
        try
        {
            var sheet = await handler.HandleAsync(sessionId, cancellationToken);

            return sheet is null
                ? TeachingProblems.SessionNotFound()
                : Results.Ok(AttendanceSheetResponse.From(sheet));
        }
        catch (InvalidOperationException exception)
        {
            return TeachingProblems.Rejected(exception.Message);
        }
    }
}

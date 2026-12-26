using Api.Home;

namespace Api.TeachingSessions;

/// <summary>
/// HTTP endpointi za termine nastave (ST-031) i evidenciju prisustva (ST-032).
/// Svi traže prijavu sesijom (politika <see cref="HomeEndpoints.SessionOnlyPolicy"/>);
/// bez prijave odgovor je 401. Identitet se nikad ne uzima iz zahteva.
/// Svaki deo je u svom fajlu, da članovi tima ne menjaju isti fajl.
/// </summary>
/// <remarks>
/// Termine i prisustvo izvođenja unose i menjaju, i spisak za prisustvo vide, samo nastavnici
/// i asistenti angažovani na tom izvođenju (<see cref="TeachingAccess"/>); ostali dobijaju 403.
/// Pregled termina za dan traži samo prijavu.
/// </remarks>
public static class TeachingEndpoints
{
    public static IEndpointRouteBuilder MapTeachingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(string.Empty)
            .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        // Kvar skladišta postaje 503 sa porukom, a ne neobrađen izuzetak (StorageFailureFilter.cs).
        group.AddEndpointFilter(StorageFailureFilter.InvokeAsync);

        // Unos termina (CreateSessionEndpoints.cs).
        group.MapCreateSession();

        // Termini za izabrani dan (SessionsForDayEndpoints.cs).
        group.MapSessionsForDay();

        // Održan ili otkazan termin (SessionStateEndpoints.cs).
        group.MapSessionStateChanges();

        // Spisak za prisustvo (AttendanceSheetEndpoints.cs).
        group.MapAttendanceSheet();

        // Unos prisustva (RecordAttendanceEndpoints.cs).
        group.MapRecordAttendance();

        return app;
    }
}

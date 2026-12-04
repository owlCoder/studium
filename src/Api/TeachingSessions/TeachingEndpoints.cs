using Api.Home;

namespace Api.TeachingSessions;

/// <summary>
/// HTTP endpointi za termine nastave (ST-031) i evidenciju prisustva (ST-032).
/// Svi traže prijavu sesijom (politika <see cref="HomeEndpoints.SessionOnlyPolicy"/>);
/// bez prijave odgovor je 401. Identitet se nikad ne uzima iz zahteva.
/// Svaki deo je u svom fajlu, da članovi tima ne menjaju isti fajl.
/// </summary>
/// <remarks>
/// Ko sme da menja termine i prisustvo (svako nastavno osoblje ili samo osoblje
/// angažovano na izvođenju) još nije potvrđeno, pa se za sada proverava samo prijava.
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

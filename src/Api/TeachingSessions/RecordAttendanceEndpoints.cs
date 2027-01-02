using System.Security.Claims;
using Api.Identity;
using Application.Attendance;
using Application.TeachingSessions;
using Domain.Attendance;

namespace Api.TeachingSessions;

/// <summary>
/// Unos ili izmena prisustva jednog studenta na održanom terminu (ST-032).
/// Izvršilac je prijavljeni korisnik iz sesije, nikad podatak iz zahteva.
/// </summary>
/// <remarks>
/// 200: sačuvan zapis; 400: stanje nije Prisutan ili Odsutan ili je napomena preduga; 401: bez prijave;
/// 400 i kada telo nije ispravan JSON, a 415 kada nije JSON (<see cref="TeachingRequestBody"/>);
/// 403: korisnik ne predaje na izvođenju termina;
/// 404: termin ne postoji; 409: termin nije održan ili student nije podoban.
/// Odbijen unos ne menja ranije zapise.
/// </remarks>
public static class RecordAttendanceEndpoints
{
    public static RouteGroupBuilder MapRecordAttendance(this RouteGroupBuilder group)
    {
        group.MapPut("/sessions/{sessionId:guid}/attendance/{studentId:guid}", RecordAsync);
        return group;
    }

    private static async Task<IResult> RecordAsync(
        Guid sessionId,
        Guid studentId,
        HttpRequest httpRequest,
        ClaimsPrincipal user,
        ISessionRepository sessions,
        IAttendanceRepository attendance,
        ITeachingStaffAccess staff,
        RecordAttendanceHandler handler,
        CancellationToken cancellationToken)
    {
        if (!user.TryGetSessionUserId(out var actorId))
            return Results.Unauthorized();

        var (request, unreadable) = await TeachingRequestBody.ReadAsync<RecordAttendanceRequest>(httpRequest, cancellationToken);
        if (request is null)
            return unreadable!;

        var session = await sessions.GetByIdAsync(sessionId, cancellationToken);
        if (session is null)
            return TeachingProblems.SessionNotFound();

        if (await TeachingAccess.CheckAsync(user, session.OfferingId, staff, cancellationToken) is { } denied)
            return denied;

        if (!TryParseState(request.State, out var state))
            return TeachingProblems.Invalid("Evidencija mora biti Prisutan ili Odsutan.");

        if (TeachingInputLimits.CheckNote(request.Note) is { } invalidNote)
            return TeachingProblems.Invalid(invalidNote);

        try
        {
            await handler.HandleAsync(session, studentId, state, actorId, request.Note, cancellationToken);
        }
        catch (ArgumentException exception)
        {
            return TeachingProblems.Invalid(exception);
        }
        catch (InvalidOperationException exception)
        {
            return TeachingProblems.Rejected(exception.Message);
        }

        var saved = await attendance.GetAsync(sessionId, cancellationToken);
        var record = saved!.Records.Single(r => r.StudentId == studentId);
        return Results.Ok(AttendanceEntryResponse.From(record));
    }

    /// <summary>
    /// Prihvata samo naziv stanja (bez obzira na velika i mala slova), ne i broj.
    /// </summary>
    private static bool TryParseState(string? value, out AttendanceState state)
    {
        var name = Enum.GetNames<AttendanceState>()
            .FirstOrDefault(n => string.Equals(n, value?.Trim(), StringComparison.OrdinalIgnoreCase));

        state = name is null ? default : Enum.Parse<AttendanceState>(name);
        return name is not null;
    }
}

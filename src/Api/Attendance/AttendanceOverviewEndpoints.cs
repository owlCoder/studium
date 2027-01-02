using System.Globalization;
using System.Security.Claims;
using Application.Access;
using Application.Attendance;
using Application.AttendanceOverview;
using Domain.AttendanceOverview;
using Infrastructure.AttendanceOverview;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Api.Attendance;

/// <summary>
/// HTTP ulaz za ST-034 (Pregled prisustva studenta). Endpointi samo čitaju identitet,
/// pozivaju handler i prevode ishod u HTTP status; poslovna pravila su u Application sloju.
/// <para>
/// Redosled: 401 bez identiteta → 400 neispravan unos → 403 nedovoljno ovlašćenje → 200.
/// Identitet se uzima iz prijave (<c>NameIdentifier</c>), nikada iz parametra zahteva (US4).
/// </para>
/// </summary>
public static class AttendanceOverviewEndpoints
{
    /// <summary>Format datuma iz specifikacije (pravilo 2.4).</summary>
    private const string DateFormat = "dd.MM.yyyy. HH:mm";

    // ── Registracija zavisnosti ─────────────────────────────────────────────

    /// <summary>
    /// Registruje handlere ST-034 nad sopstvenim demo adapterima (izvođenje ERS ST-034 demo).
    /// <para>
    /// Portovi <see cref="IEligibilityProvider"/>, <see cref="IAttendanceRepository"/> i
    /// <see cref="IMembershipReader"/> su zajednički i u <c>Program.cs</c> ih već registruju
    /// ST-031/032 i ST-018 za svoje podatke. Zato se ovde NE registruju u kontejner (to bi
    /// pregazilo tuđe ili bilo pregaženo), nego se demo adapteri predaju samo handlerima
    /// ST-034. Zamena pravim podacima je izmena samo ove metode: handleri se ne menjaju.
    /// </para>
    /// </summary>
    public static IServiceCollection AddAttendanceOverview(this IServiceCollection services)
    {
        var demo = AttendanceOverviewDemoData.Create();

        // Sopstveni port ST-034: niko ga drugi ne registruje.
        services.TryAddSingleton<ITeachingSessionReader>(demo.Sessions);

        services.AddScoped(_ => new GetMyAttendanceHandler(
            demo.Memberships, demo.Sessions, demo.Eligibility, demo.Attendance));
        services.AddScoped(_ => new GetGroupAttendanceHandler(
            demo.Memberships, demo.Sessions, demo.Eligibility, demo.Attendance));

        return services;
    }

    // ── Rute ────────────────────────────────────────────────────────────────

    public static IEndpointRouteBuilder MapAttendanceOverviewEndpoints(this IEndpointRouteBuilder app)
    {
        // US1, US3, US4: lični pregled prijavljenog studenta.
        app.MapGet("/offerings/{offeringId:guid}/attendance/me", GetMyAttendanceAsync);

        // US2, US4: pregled grupe za nastavnika ili asistenta.
        app.MapGet("/offerings/{offeringId:guid}/attendance", GetGroupAttendanceAsync);

        return app;
    }

    // ── Obrada zahteva ──────────────────────────────────────────────────────

    private static async Task<IResult> GetMyAttendanceAsync(
        Guid offeringId,
        HttpContext httpContext,
        GetMyAttendanceHandler handler,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(httpContext, out var userId))
        {
            return Results.Unauthorized();
        }

        // Uloga Student se ovde samo pretpostavlja; handler je potvrđuje proverom
        // aktivnog studentskog članstva na izvođenju (skladište D2).
        var result = await handler.HandleAsync(
            new UserContext(userId, UserRole.Student), offeringId, cancellationToken);

        if (!result.IsAllowed)
        {
            return Forbidden(MyAttendanceResult.ForbiddenMessage);
        }

        return Results.Ok(new MyAttendanceResponse(
            offeringId,
            SummaryResponse.From(result.Summary!),
            result.Sessions
                .Select(s => new SessionResponse(
                    s.SessionId,
                    s.Kind,
                    s.StartsAt.ToString(DateFormat, CultureInfo.InvariantCulture),
                    s.State.ToString()))
                .ToArray()));
    }

    private static async Task<IResult> GetGroupAttendanceAsync(
        Guid offeringId,
        Guid? groupId,
        DateOnly? from,
        DateOnly? to,
        string? kind,
        HttpContext httpContext,
        GetGroupAttendanceHandler handler,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(httpContext, out var userId))
        {
            return Results.Unauthorized();
        }

        // Uloga se potvrđuje u handleru proverom angažovanja (nastavnik ili asistent).
        var result = await handler.HandleAsync(
            new UserContext(userId, UserRole.Teacher),
            new GroupAttendanceQuery(offeringId, groupId, from, to, kind),
            cancellationToken);

        return result.Status switch
        {
            GroupAttendanceStatus.InvalidInput => Results.BadRequest(new { message = result.Error }),
            GroupAttendanceStatus.Forbidden => Forbidden(result.Error ?? MyAttendanceResult.ForbiddenMessage),
            _ => Results.Ok(new GroupAttendanceResponse(
                offeringId,
                result.HeldSessions,
                result.HasNoHeldSessions ? GroupAttendanceResult.NoHeldSessionsMessage : null,
                result.Rows
                    .Select(r => new StudentRowResponse(r.StudentId, SummaryResponse.From(r.Summary)))
                    .ToArray()))
        };
    }

    // ── Pomoćne funkcije ────────────────────────────────────────────────────

    private static bool TryGetUserId(HttpContext httpContext, out Guid userId)
    {
        var claim = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out userId) && userId != Guid.Empty;
    }

    /// <summary>403 sa porukom (pravilo 2.6: korisniku se saopštava razlog).</summary>
    private static IResult Forbidden(string message) =>
        Results.Json(new { message }, statusCode: StatusCodes.Status403Forbidden);
}

// ── Oblik odgovora (bez ID-a studenta u ličnom pregledu) ───────────────────

public sealed record SummaryResponse(
    int HeldSessions,
    int Present,
    int Absent,
    int Unrecorded,
    decimal? Percentage,
    string PercentageText)
{
    public static SummaryResponse From(AttendanceSummary summary) =>
        new(summary.HeldSessions, summary.Present, summary.Absent, summary.Unrecorded,
            summary.Percentage, summary.PercentageText());
}

public sealed record SessionResponse(Guid SessionId, string Kind, string StartsAt, string State);

public sealed record MyAttendanceResponse(
    Guid OfferingId,
    SummaryResponse Summary,
    IReadOnlyList<SessionResponse> Sessions);

public sealed record StudentRowResponse(Guid StudentId, SummaryResponse Summary);

public sealed record GroupAttendanceResponse(
    Guid OfferingId,
    int HeldSessions,
    string? Message,
    IReadOnlyList<StudentRowResponse> Students);

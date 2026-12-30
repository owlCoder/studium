using System.Globalization;
using System.Security.Claims;
using Application.Access;
using Application.Notifications;
using Domain.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

/// <summary>
/// Obaveštenja prijavljenog korisnika (ST-017, KT2 US-05, US-06, US-07 i US-08).
/// Korisnik se uzima iz prijave (claim NameIdentifier), nikad iz parametra zahteva.
/// Vreme se prikazuje u vremenskoj zoni Beograda, a ne u UTC.
/// </summary>
[Authorize]
[ApiController]
[Route("api/notifications")]
public sealed class NotificationsController : ControllerBase
{
    private const string TimeFormat = "dd.MM.yyyy. HH:mm";
    private static readonly TimeZoneInfo LocalZone =
        TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Belgrade", out var zone) ? zone
        : TimeZoneInfo.TryFindSystemTimeZoneById("Central European Standard Time", out var windowsZone) ? windowsZone
        : TimeZoneInfo.Utc;

    private readonly ListMyNotificationsHandler _list;
    private readonly MarkNotificationReadHandler _markRead;
    private readonly OpenNotificationHandler _open;
    private readonly IUserRoleReader _roles;

    public NotificationsController(
        ListMyNotificationsHandler list,
        MarkNotificationReadHandler markRead,
        OpenNotificationHandler open,
        IUserRoleReader roles)
    {
        _list = list;
        _markRead = markRead;
        _open = open;
        _roles = roles;
    }

    /// <summary>
    /// GET /api/notifications: moja obaveštenja i broj nepročitanih.
    /// Ako skladište ne radi, 503 sa porukom umesto prazne liste.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(new { message = "Korisnik nije autentifikovan." });

        var result = await _list.HandleAsync(userId, cancellationToken);

        // Sprint 3, US-03 (zahtev 4.3): neuspelo učitavanje nije prazna lista.
        if (!result.IsAvailable)
            return StatusCode(503, new { message = result.Error }); // 503 Service Unavailable

        return Ok(new
        {
            unreadCount = result.UnreadCount,
            items = result.Items.Select(i => new
            {
                id = i.Id,
                eventType = i.EventType.ToString(),
                summary = i.Summary,
                createdAt = TimeZoneInfo.ConvertTime(i.CreatedAt, LocalZone)
                    .ToString(TimeFormat, CultureInfo.InvariantCulture),
                isRead = i.IsRead
            })
        });
    }

    /// <summary>
    /// POST /api/notifications/{id}/read: označi moje obaveštenje kao pročitano.
    /// Tuđe obaveštenje dobija isti odgovor kao nepostojeće; ponovno označavanje nije greška.
    /// Ako skladište ne radi, 503 sa porukom (sprint 3, US-04).
    /// </summary>
    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(new { message = "Korisnik nije autentifikovan." });

        var result = await _markRead.HandleAsync(id, userId, cancellationToken);

        return result switch
        {
            MarkNotificationReadResult.Marked => NoContent(),
            // Sprint 3, US-04: skladište ne radi nije isto što i "nije pronađeno".
            MarkNotificationReadResult.Unavailable =>
                StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = MyNotificationsResult.UnavailableMessage }),
            _ => NotFound(new { message = "Obaveštenje nije pronađeno." })
        };
    }

    /// <summary>
    /// POST /api/notifications/{id}/open: otvori moje obaveštenje (US-07, US-08).
    /// Obaveštenje se označi kao pročitano. Ako je izvor dostupan, vraća vezu ka njemu;
    /// inače vraća razlog, bez otkrivanja sadržaja izvora:
    /// 404 nije pronađeno (i za tuđe), 410 povučeno, 403 više nema pristup,
    /// 503 skladište obaveštenja ne radi (sprint 3, US-04).
    /// </summary>
    [HttpPost("{id:guid}/open")]
    public async Task<IActionResult> Open(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(new { message = "Korisnik nije autentifikovan." });

        var role = await _roles.GetRoleAsync(userId, cancellationToken);
        var result = await _open.HandleAsync(id, new UserContext(userId, role), cancellationToken);

        return result.Outcome switch
        {
            OpenNotificationOutcome.Opened when result.Source is { } source =>
                Ok(new { link = LinkFor(source) }),
            OpenNotificationOutcome.Withdrawn => StatusCode(StatusCodes.Status410Gone, new { message = result.Message }),
            OpenNotificationOutcome.NoAccess => StatusCode(StatusCodes.Status403Forbidden, new { message = result.Message }),
            OpenNotificationOutcome.Unavailable => StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = result.Message }),
            _ => NotFound(new { message = OpenNotificationResult.NotFound().Message })
        };
    }

    private static string LinkFor(SourceReference source)
    {
        var section = source.Type switch
        {
            SourceType.CourseOffering => "offerings",
            SourceType.Announcement => "announcements",
            SourceType.Material => "materials",
            SourceType.Assignment => "assignments",
            SourceType.Submission => "submissions",
            _ => "content"
        };

        return $"/{section}/{source.Id}";
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out userId) && userId != Guid.Empty;
    }
}

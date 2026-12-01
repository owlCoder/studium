using System.Globalization;
using System.Security.Claims;
using Application.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

/// <summary>
/// Obaveštenja prijavljenog korisnika (ST-017, KT2 US-05 i US-06).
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

    public NotificationsController(ListMyNotificationsHandler list, MarkNotificationReadHandler markRead)
    {
        _list = list;
        _markRead = markRead;
    }

    /// <summary>GET /api/notifications: moja obaveštenja i broj nepročitanih.</summary>
    [HttpGet]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(new { message = "Korisnik nije autentifikovan." });

        var result = await _list.HandleAsync(userId, cancellationToken);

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
    /// </summary>
    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(new { message = "Korisnik nije autentifikovan." });

        var result = await _markRead.HandleAsync(id, userId, cancellationToken);

        return result == MarkNotificationReadResult.Marked
            ? NoContent()
            : NotFound(new { message = "Obaveštenje nije pronađeno." });
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out userId) && userId != Guid.Empty;
    }
}

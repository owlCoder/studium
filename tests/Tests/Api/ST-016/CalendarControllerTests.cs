using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studium.Application.ST016.Queries;

namespace Studium.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/calendar")]
public class CalendarController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetMonthlyCalendar(
        [FromQuery] Guid izvodjenjeId,
        [FromQuery] int godina,
        [FromQuery] int mesec,
        CancellationToken ct)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(userIdClaim, out var korisnikId))
        {
            return Unauthorized();
        }

        if (godina < 2000 || godina > 2100 || mesec < 1 || mesec > 12)
        {
            return BadRequest("Godina ili mesec nisu validni.");
        }

        var query = new GetMonthlyCalendarQuery(izvodjenjeId, korisnikId, godina, mesec);
        var events = await sender.Send(query, ct);
        return Ok(events);
    }
}
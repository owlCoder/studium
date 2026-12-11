using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studium.Application.ST015.Queries;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Studium.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class StudentRokoviController : ControllerBase
{
    private readonly ISender _sender;

    public StudentRokoviController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet("zadatci/{zadatakId:guid}/studenti/{studentId:guid}/primenljivi-rok")]
    public async Task<IActionResult> GetPrimenljiviRok(
        Guid zadatakId,
        Guid studentId,
        [FromQuery] bool jeDorada = false)
    {
        if (!TryGetAkter(out var akterId, out var jeNastavnik))
            return Unauthorized();

        try
        {
            var query = new GetPrimenljiviRokQuery(studentId, zadatakId, akterId, jeNastavnik, jeDorada);
            var rezultat = await _sender.Send(query);
            return Ok(rezultat);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { Message = ex.Message });
        }
    }

    [HttpGet("zadatci/{zadatakId:guid}/studenti/{studentId:guid}/provera-predaje")]
    public async Task<IActionResult> ProveriPredajuRoka(
        Guid zadatakId,
        Guid studentId,
        [FromQuery] DateTime vremePredaje,
        [FromQuery] bool jeDorada = false)
    {
        if (!TryGetAkter(out var akterId, out var jeNastavnik))
            return Unauthorized();

        try
        {
            var query = new ProveriPredajuRokaQuery(studentId, zadatakId, vremePredaje, akterId, jeNastavnik, jeDorada);
            var rezultat = await _sender.Send(query);
            return Ok(rezultat);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { Message = ex.Message });
        }
    }

    private bool TryGetAkter(out Guid akterId, out bool jeNastavnik)
    {
        jeNastavnik = User.IsInRole("Nastavnik");
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(userIdClaim, out akterId);
    }
}
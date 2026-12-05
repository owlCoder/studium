using System.Security.Claims;
using Application.ContentAudience;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Api;

// Priča AO: registracija u zajednickom Sprint2Registration (partial metoda).
public static partial class Sprint2Registration
{
    static partial void RegisterAudienceView(IServiceCollection services)
    {
        services.AddScoped<GetContentTargetAudienceHandler>();
    }

    // Prikaz trenutne ciljne publike sadrzaja (nastavnik koji sme da ureduje sadrzaj). Samo Development,
    // isto kao i POST ruta u Program.cs (u KT1 nema pravog izdavanja identiteta).
    static partial void MapAudienceView(WebApplication app)
    {
        app.MapGet("/contents/{contentId:guid}/target-audience", async (
            Guid contentId,
            GetContentTargetAudienceHandler handler,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var userIdClaim = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? httpContext.User.FindFirst("sub")?.Value;

            if (!Guid.TryParse(userIdClaim, out var instructorId))
            {
                return Results.Unauthorized();
            }

            try
            {
                return Results.Ok(await handler.Handle(contentId, instructorId, ct));
            }
            catch (ArgumentException ex) { return Results.BadRequest(ex.Message); }                      // 400
            catch (KeyNotFoundException ex) { return Results.NotFound(ex.Message); }                        // 404
            catch (UnauthorizedAccessException) { return Results.StatusCode(StatusCodes.Status403Forbidden); } // 403
        })
        .RequireAuthorization();
    }
}



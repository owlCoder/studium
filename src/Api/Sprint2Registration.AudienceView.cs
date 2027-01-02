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

            var result = await handler.Handle(contentId, instructorId, ct);

            return result.IsSuccess
                ? Results.Ok(result.Value)                  // 200
                : GroupHttp.ToHttpResult(result.Error);     // 400 / 403 / 404
        })
        .RequireAuthorization();
    }
}



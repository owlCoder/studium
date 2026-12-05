using System.Security.Claims;
using Api.Home;
using Api.Identity;
using Application.Contributions;
using Domain.Common;

namespace Api;

public static class ContributionEndpoints
{
    public record ReviewRequest(string? Note);
    // PRIVREMENO: dok nema autentifikacije, pozivalac se prosledjuje kao userId i role.
    // Kad se uvede autentifikacija, Viewer treba da se cita iz identiteta.
    private static IResult Review(Guid userId, string role, Func<Viewer, ReviewResult> action)
    {
        if (!Enum.TryParse<ViewerRole>(role, ignoreCase: true, out var parsedRole))
        {
            return Results.BadRequest(new { error = "Uloga mora biti Student ili Teacher." });
        }

        var result = action(new Viewer(userId, parsedRole));

        return result.Success
            ? Results.Ok(new { message = result.Message })
            : Results.BadRequest(new { error = result.Message });
    }
    public static IEndpointRouteBuilder MapContributionEndpoints(this IEndpointRouteBuilder app)
    {
        // Pregled (Read): traži prijavu sesijom. ID korisnika daje sesija, nikad zahtev (query, ruta, telo, zaglavlja);
        // nastavno osoblje je samo ko je angažovan na izvođenju kome doprinos pripada (ViewerResolver).
        // Doprinos koji ne postoji i doprinos na koji pozivalac nema pravo daju isti odgovor (404).
        var group = app.MapGroup("/contributions")
            .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        // Lista: sopstveni doprinosi, a nastavno osoblje vidi i doprinose izvođenja na kojima je angažovano.
        group.MapGet("", async (
            ClaimsPrincipal user,
            ViewerResolver viewers,
            IContributionReadService service,
            CancellationToken cancellationToken) =>
        {
            if (!user.TryGetSessionUserId(out var userId))
                return Results.Unauthorized();

            var viewer = await viewers.ResolveAsync(userId, cancellationToken);
            return ToHttp(service.List(viewer));
        });

        group.MapGet("/{id:guid}", async (
            Guid id,
            ClaimsPrincipal user,
            ViewerResolver viewers,
            IContributionReadService service,
            CancellationToken cancellationToken) =>
        {
            if (!user.TryGetSessionUserId(out var userId))
                return Results.Unauthorized();

            var viewer = await viewers.ResolveAsync(userId, cancellationToken);
            return ToHttp(service.GetDetails(viewer, id));
        });

        app.MapPost("/contributions/{id:guid}/confirm",
            (Guid id, Guid userId, string role, ReviewRequest request, ContributionReviewHandler handler) =>
                Review(userId, role, viewer => handler.Confirm(viewer, id, request.Note ?? string.Empty)));

        app.MapPost("/contributions/{id:guid}/return",
            (Guid id, Guid userId, string role, ReviewRequest request, ContributionReviewHandler handler) =>
                Review(userId, role, viewer => handler.ReturnForSupplement(viewer, id, request.Note ?? string.Empty)));

        return app;
    }

    // Kod greške (ne poruka) odlučuje o statusu: Api ne zna pravila, samo prevodi ishod.
    private static IResult ToHttp<T>(Result<T> result)
    {
        if (result.IsSuccess)
            return Results.Ok(result.Value);

        var body = new { error = ContributionErrorCodes.MessageFor(result.Error) };
        return result.Error switch
        {
            ContributionErrorCodes.UserRequired => Results.Unauthorized(),
            ContributionErrorCodes.NotAvailable => Results.NotFound(body),
            _ => Results.BadRequest(body)
        };
    }
}

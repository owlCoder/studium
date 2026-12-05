using System.Security.Claims;
using Api.Home;
using Api.Identity;
using Application.Contributions;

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
        var reading = app.MapGroup("/contributions")
            .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        // Lista: sopstveni doprinosi, a nastavno osoblje vidi i doprinose izvođenja na kojima je angažovano.
        reading.MapGet("", async (
            ClaimsPrincipal user,
            ViewerResolver viewers,
            ContributionQueries queries,
            CancellationToken cancellationToken) =>
        {
            if (!user.TryGetSessionUserId(out var userId))
                return Results.Unauthorized();

            var viewer = await viewers.ResolveAsync(userId, cancellationToken);
            return Results.Ok(queries.List(viewer));
        });

        reading.MapGet("/{id:guid}", async (
            Guid id,
            ClaimsPrincipal user,
            ViewerResolver viewers,
            ContributionQueries queries,
            CancellationToken cancellationToken) =>
        {
            if (!user.TryGetSessionUserId(out var userId))
                return Results.Unauthorized();

            var viewer = await viewers.ResolveAsync(userId, cancellationToken);
            return queries.TryGetDetails(viewer, id, out var dto, out var error)
                ? Results.Ok(dto)
                : Results.NotFound(new { error });
        });

        app.MapPost("/contributions/{id:guid}/confirm",
            (Guid id, Guid userId, string role, ReviewRequest request, ContributionReviewHandler handler) =>
                Review(userId, role, viewer => handler.Confirm(viewer, id, request.Note ?? string.Empty)));

        app.MapPost("/contributions/{id:guid}/return",
            (Guid id, Guid userId, string role, ReviewRequest request, ContributionReviewHandler handler) =>
                Review(userId, role, viewer => handler.ReturnForSupplement(viewer, id, request.Note ?? string.Empty)));

        return app;
    }
}

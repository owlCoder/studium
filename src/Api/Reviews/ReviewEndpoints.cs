using System.Security.Claims;
using System.Text.Json.Serialization;
using Api.Home;
using Api.Identity;
using Application.Reviews;
using Domain.Reviews;

namespace Api.Reviews;

/// <summary>
/// ST-014: pregled rada. Autor je uvek korisnik iz sesije; <c>RadId</c> je ID predaje.
/// 401 bez sesije, 404 kad predaja ili nacrt ne postoje, 403 kad korisnik nije angažovan
/// na izvođenju ili nije autor nacrta, 409 kad je pregled već objavljen, 400 za neispravan unos.
/// Ishod se šalje kao tekst ("Prihvacen", "PotrebnaDorada"); broj se i dalje prihvata.
/// </summary>
public static class ReviewEndpoints
{
    public sealed record SaveReviewDraftRequest(
        Guid RadId,
        string? Komentar,
        [property: JsonConverter(typeof(JsonStringEnumConverter))] ReviewOutcome? Outcome);

    public sealed record PublishReviewRequest(
        Guid RadId,
        [property: JsonConverter(typeof(JsonStringEnumConverter))] ReviewOutcome Outcome,
        DateTime? NoviRok);

    public sealed record PublishedReviewResponse(
        Guid RadId,
        string Komentar,
        string Outcome,
        DateTime? NoviRok);

    public static IEndpointRouteBuilder MapReviewEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reviews")
            .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        // Čuvanje i izmena nacrta pregleda.
        group.MapPost("/drafts", async (
            SaveReviewDraftRequest request,
            ClaimsPrincipal user,
            SaveReviewDraftHandler handler,
            CancellationToken cancellationToken) =>
        {
            if (!user.TryGetSessionUserId(out var userId))
                return Results.Unauthorized();

            var result = await handler.HandleAsync(new SaveReviewDraftCommand
            {
                RadId = request.RadId,
                Komentar = request.Komentar,
                AutorId = userId,
                Outcome = request.Outcome
            }, cancellationToken);

            return ToHttp(result, "Nacrt pregleda je uspešno sačuvan.");
        });

        // Objava pregleda studentu.
        group.MapPost("/publish", async (
            PublishReviewRequest request,
            ClaimsPrincipal user,
            PublishReviewHandler handler,
            CancellationToken cancellationToken) =>
        {
            if (!user.TryGetSessionUserId(out var userId))
                return Results.Unauthorized();

            var result = await handler.HandleAsync(new PublishReviewCommand
            {
                RadId = request.RadId,
                AutorId = userId,
                Outcome = request.Outcome,
                NoviRok = request.NoviRok
            }, cancellationToken);

            return ToHttp(result, "Pregled rada je uspešno objavljen.");
        });

        // Uvid u objavljen pregled: student vlasnik predaje ili angažovano osoblje.
        group.MapGet("/{radId:guid}", async (
            Guid radId,
            ClaimsPrincipal user,
            GetPublishedReviewHandler handler,
            CancellationToken cancellationToken) =>
        {
            if (!user.TryGetSessionUserId(out var userId))
                return Results.Unauthorized();

            var result = await handler.HandleAsync(
                new GetPublishedReviewQuery { RadId = radId, KorisnikId = userId }, cancellationToken);

            return result switch
            {
                { Access: ReviewAccess.NotFound } => Results.NotFound(),
                { Access: ReviewAccess.Forbidden } => Results.StatusCode(StatusCodes.Status403Forbidden),
                { Review: null } => Results.NotFound(new { message = "Pregled rada još nije objavljen." }),
                { Review: { } r } => Results.Ok(new PublishedReviewResponse(r.RadId, r.Komentar, r.Outcome.ToString(), r.NoviRok)),
            };
        });

        return app;
    }

    private static IResult ToHttp(ReviewCommandResult result, string successMessage) => result switch
    {
        ReviewCommandResult.Success => Results.Ok(new { message = successMessage }),
        ReviewCommandResult.NotFound => Results.NotFound(new { message = "Predaja ili nacrt pregleda ne postoje." }),
        ReviewCommandResult.Forbidden => Results.StatusCode(StatusCodes.Status403Forbidden),
        ReviewCommandResult.AlreadyPublished => Results.Conflict(new { message = "Pregled je već objavljen i ne može se menjati." }),
        _ => Results.BadRequest(new
        {
            message = "Neispravni podaci: komentar je obavezan, a novi rok u budućnosti se zadaje samo za ishod 'Potrebna dorada'."
        }),
    };
}

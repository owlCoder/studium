using System.Security.Claims;
using System.Text.Json.Serialization;
using Api.Home;
using Api.Identity;
using Application.Reviews;
using Domain.Reviews;
using Domain.Results;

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

            if (!result.IsSuccess)
                return ToHttp(result.Error);

            var r = result.Value;
            return Results.Ok(new PublishedReviewResponse(r.RadId, r.Komentar, r.Outcome.ToString(), r.NoviRok));
        });

        return app;
    }

    private static IResult ToHttp(Result result, string successMessage) =>
        result.IsSuccess ? Results.Ok(new { message = successMessage }) : ToHttp(result.Error);

    /// <summary>Jedino mesto gde se greška pregleda (<see cref="ReviewErrors"/>) prevodi u HTTP odgovor.</summary>
    private static IResult ToHttp(Error error)
    {
        if (error == ReviewErrors.NotFound)
            return Results.NotFound(new { message = error.Message });

        if (error == ReviewErrors.NotPublished)
            return Results.NotFound(new { message = error.Message });

        if (error == ReviewErrors.Forbidden)
            return Results.StatusCode(StatusCodes.Status403Forbidden);

        if (error == ReviewErrors.AlreadyPublished || error == ReviewErrors.AlreadyExists)
            return Results.Conflict(new { message = error.Message });

        if (error == ReviewErrors.InvalidInput
            || error == ReviewErrors.EmptyComment
            || error == ReviewErrors.NoviRokRequired
            || error == ReviewErrors.NoviRokNotAllowed)
            return Results.BadRequest(new { message = error.Message });

        return Results.StatusCode(StatusCodes.Status500InternalServerError);
    }
}

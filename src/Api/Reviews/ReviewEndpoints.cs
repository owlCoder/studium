using System;
using System.Security.Claims;
using System.Threading;
using Api.Home;
using Api.Identity;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Studium.Application;
using Studium.Domain.Enums;

namespace Api.Reviews;

public static class ReviewEndpoints
{
    public sealed record SaveReviewDraftRequest(
        Guid RadId,
        string Komentar,
        ReviewOutcome? Outcome);

    public sealed record PublishReviewRequest(
        Guid RadId,
        ReviewOutcome Outcome,
        DateTime? NoviRok);

    public static IEndpointRouteBuilder MapReviewEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reviews")
            .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        // 1. Čuvanje i izmena nacrta pregleda
        group.MapPost("/drafts", async (
            SaveReviewDraftRequest request,
            ClaimsPrincipal user,
            SaveReviewDraftHandler handler,
            CancellationToken cancellationToken) =>
        {
            if (!user.TryGetSessionUserId(out var userId))
            {
                return Results.Unauthorized();
            }

            var command = new SaveReviewDraftCommand
            {
                RadId = request.RadId,
                Komentar = request.Komentar,
                AutorId = userId.ToString(),
                Outcome = request.Outcome
            };

            var success = await handler.HandleAsync(command, cancellationToken);
            if (!success)
            {
                return Results.BadRequest(new
                {
                    message = "Nije moguće sačuvati ili izmeniti nacrt (neispravni podaci, niste autor nacrta ili je pregled već objavljen)."
                });
            }

            return Results.Ok(new { message = "Nacrt pregleda je uspešno sačuvan." });
        });

        // 2. Objavljivanje pregleda (završetak ocenjivanja rada)
        group.MapPost("/publish", async (
            PublishReviewRequest request,
            ClaimsPrincipal user,
            PublishReviewHandler handler,
            CancellationToken cancellationToken) =>
        {
            if (!user.TryGetSessionUserId(out var userId))
            {
                return Results.Unauthorized();
            }

            var command = new PublishReviewCommand
            {
                RadId = request.RadId,
                AutorId = userId.ToString(),
                Outcome = request.Outcome,
                NoviRok = request.NoviRok
            };

            var success = await handler.HandleAsync(command, cancellationToken);
            if (!success)
            {
                return Results.BadRequest(new
                {
                    message = "Nije moguće objaviti pregled (nacrt ne postoji, niste autor, pregled je već objavljen ili nedostaje validan novi rok)."
                });
            }

            return Results.Ok(new { message = "Pregled rada je uspešno objavljen." });
        });

        return app;
    }
}
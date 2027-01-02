using Api.Home;
using Api.Identity;
using Application;
using Application.Submissions;
using Domain.Results;

namespace Api.Submissions;

/// <summary>
/// ST-013 (tim 8): HTTP ulaz za pregled pristiglih radova. Pravila (važeća predaja, liste,
/// brojači, pravo pristupa) su u <see cref="SubmissionOverviewService"/>; endpoint samo uzima
/// identitet iz sesije, poziva servis i prevodi ishod u HTTP status.
/// Servis vraća <see cref="Result{T}"/>; šifra greške se ovde prevodi u status:
/// 401 bez sesije, 403 bez aktivnog angažovanja na izvođenju zadatka, 404 za nepoznat zapis.
/// Opcioni filter <c>?filter=bez-predaje|nepregledano|pregledano</c> vraća samo jednu listu;
/// brojači se i tada vraćaju za sve tri kategorije. Nepoznata vrednost filtera daje 400.
/// </summary>
public static class SubmissionReviewEndpoints
{
    public static IEndpointRouteBuilder MapSubmissionReviewEndpoints(this IEndpointRouteBuilder app)
    {
        // Tri liste i brojači iz istog čitanja, pa brojač uvek odgovara dužini liste.
        app.MapGet("/api/zadaci/{taskId:guid}/pregled-predaja", (
            Guid taskId,
            string? filter,
            System.Security.Claims.ClaimsPrincipal user,
            ISubmissionOverviewService service) =>
            HandleAsync(user, async staffId =>
            {
                SubmissionReviewCategory? category = null;
                if (filter is not null)
                {
                    if (!TryParseFilter(filter, out var parsed))
                        return Results.BadRequest(new { error = $"Nepoznat filter. Dozvoljeno: {string.Join(", ", FilterKeys.Values)}." });
                    category = parsed;
                }

                var result = await service.GetTaskSubmissionReviewAsync(taskId, staffId);
                if (!result.IsSuccess)
                    return ToErrorResult(result.Error);

                var lists = result.Value;
                if (category is not { } c)
                    return Results.Ok(ToResponse(lists));

                var filtered = lists.ListFor(c);
                return filtered.IsSuccess
                    ? Results.Ok(ToFilteredResponse(lists, c, filtered.Value))
                    : ToErrorResult(filtered.Error);
            }))
            .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        // Otvaranje konkretne predaje (sadržaj rada); pravo se proverava i ovde, ne samo na listi.
        app.MapGet("/api/predaje/{submissionId:guid}", (
            Guid submissionId,
            System.Security.Claims.ClaimsPrincipal user,
            ISubmissionOverviewService service) =>
            HandleAsync(user, async staffId =>
            {
                var result = await service.GetSubmissionOverviewAsync(submissionId, staffId);
                if (!result.IsSuccess)
                    return ToErrorResult(result.Error);

                var overview = result.Value;
                return Results.Ok(new SubmissionResponse(
                    overview.SubmissionId, overview.TaskTitle, overview.MemberName,
                    overview.ContentUrl, overview.SubmittedAt, overview.Status.ToString()));
            }))
            .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        return app;
    }

    private static async Task<IResult> HandleAsync(
        System.Security.Claims.ClaimsPrincipal user, Func<Guid, Task<IResult>> action)
    {
        if (!user.TryGetSessionUserId(out var staffId))
            return Results.Unauthorized();

        return await action(staffId);
    }

    /// <summary>Jedino mesto gde se šifra greške pregleda prevodi u HTTP odgovor.</summary>
    private static IResult ToErrorResult(Error error)
    {
        if (error == SubmissionAccessPolicy.UnauthenticatedError)
            return Results.Unauthorized();

        if (error == SubmissionAccessPolicy.AccessDeniedError
            || error == SubmissionAccessPolicy.StaffOnlyError
            || error == SubmissionAccessPolicy.NotAssignedToOfferingError)
            return Results.StatusCode(StatusCodes.Status403Forbidden);

        if (error == SubmissionReviewErrors.TaskNotFound || error == SubmissionReviewErrors.SubmissionNotFound)
            return Results.NotFound();

        if (error == SubmissionReviewErrors.InvalidCategory)
            return Results.BadRequest(new { error = error.Message });

        return Results.StatusCode(StatusCodes.Status500InternalServerError);
    }

    /// <summary>Vrednosti filtera u URL-u, iste kao nazivi kategorija u specifikaciji.</summary>
    private static readonly IReadOnlyDictionary<SubmissionReviewCategory, string> FilterKeys =
        new Dictionary<SubmissionReviewCategory, string>
        {
            [SubmissionReviewCategory.WithoutSubmission] = "bez-predaje",
            [SubmissionReviewCategory.Unreviewed] = "nepregledano",
            [SubmissionReviewCategory.Reviewed] = "pregledano",
        };

    private static bool TryParseFilter(string value, out SubmissionReviewCategory category)
    {
        var normalized = value.Trim();
        foreach (var (key, text) in FilterKeys)
        {
            if (string.Equals(text, normalized, StringComparison.OrdinalIgnoreCase))
            {
                category = key;
                return true;
            }
        }

        category = default;
        return false;
    }

    private static ReviewEntryResponse Entry(SubmissionReviewEntry e) => new(
        e.Student.MemberId,
        e.Student.FullName,
        e.ValidSubmission?.SubmissionId,
        e.ValidSubmission?.ContentUrl,
        e.ValidSubmission?.SubmittedAt,
        e.ValidSubmission?.Status.ToString(),
        FilterKeys[e.Category]);

    private static ReviewCountsResponse Counts(TaskSubmissionReviewLists lists)
    {
        var counters = SubmissionReviewCounters.FromLists(lists);
        return new ReviewCountsResponse(counters.WithoutSubmission, counters.Unreviewed, counters.Reviewed);
    }

    private static FilteredSubmissionReviewResponse ToFilteredResponse(
        TaskSubmissionReviewLists lists, SubmissionReviewCategory category, IReadOnlyList<SubmissionReviewEntry> items) =>
        new(lists.TaskId, FilterKeys[category], Counts(lists), items.Select(Entry).ToList());

    private static TaskSubmissionReviewResponse ToResponse(TaskSubmissionReviewLists lists)
    {
        return new TaskSubmissionReviewResponse(
            lists.TaskId,
            Counts(lists),
            lists.WithoutSubmission.Select(Entry).ToList(),
            lists.Unreviewed.Select(Entry).ToList(),
            lists.Reviewed.Select(Entry).ToList());
    }
}

public sealed record SubmissionResponse(
    Guid SubmissionId,
    string TaskTitle,
    string MemberName,
    string ContentUrl,
    DateTime SubmittedAt,
    string Status);

public sealed record ReviewCountsResponse(int WithoutSubmission, int Unreviewed, int Reviewed);

/// <summary>
/// Red pregleda: student, vreme predaje i stanje (bez-predaje, nepregledano, pregledano).
/// Za studenta bez predaje polja predaje su null (nema fiktivnog rada).
/// </summary>
public sealed record ReviewEntryResponse(
    Guid StudentId,
    string FullName,
    Guid? SubmissionId,
    string? ContentUrl,
    DateTime? SubmittedAt,
    string? Status,
    string State);

/// <summary>Odgovor sa filterom: jedna lista i brojači za sve tri kategorije.</summary>
public sealed record FilteredSubmissionReviewResponse(
    Guid TaskId,
    string Filter,
    ReviewCountsResponse Counts,
    IReadOnlyList<ReviewEntryResponse> Items);

public sealed record TaskSubmissionReviewResponse(
    Guid TaskId,
    ReviewCountsResponse Counts,
    IReadOnlyList<ReviewEntryResponse> WithoutSubmission,
    IReadOnlyList<ReviewEntryResponse> Unreviewed,
    IReadOnlyList<ReviewEntryResponse> Reviewed);

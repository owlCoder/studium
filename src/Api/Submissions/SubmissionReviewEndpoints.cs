using Api.Home;
using Api.Identity;
using Application;
using Application.Submissions;

namespace Api.Submissions;

/// <summary>
/// ST-013 (tim 8): HTTP ulaz za pregled pristiglih radova. Pravila (važeća predaja, liste,
/// brojači, pravo pristupa) su u <see cref="SubmissionOverviewService"/>; endpoint samo uzima
/// identitet iz sesije, poziva servis i prevodi ishod u HTTP status.
/// 401 bez sesije, 403 bez aktivnog angažovanja na izvođenju zadatka, 404 za nepoznat zapis.
/// </summary>
public static class SubmissionReviewEndpoints
{
    public static IEndpointRouteBuilder MapSubmissionReviewEndpoints(this IEndpointRouteBuilder app)
    {
        // Tri liste i brojači iz istog čitanja, pa brojač uvek odgovara dužini liste.
        app.MapGet("/api/zadaci/{taskId:guid}/pregled-predaja", (
            Guid taskId,
            System.Security.Claims.ClaimsPrincipal user,
            ISubmissionOverviewService service) =>
            HandleAsync(user, async staffId =>
                Results.Ok(ToResponse(await service.GetTaskSubmissionReviewAsync(taskId, staffId)))))
            .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);

        // Otvaranje konkretne predaje (sadržaj rada); pravo se proverava i ovde, ne samo na listi.
        app.MapGet("/api/predaje/{submissionId:guid}", (
            Guid submissionId,
            System.Security.Claims.ClaimsPrincipal user,
            ISubmissionOverviewService service) =>
            HandleAsync(user, async staffId =>
            {
                var overview = await service.GetSubmissionOverviewAsync(submissionId, staffId);
                return overview is null
                    ? Results.NotFound()
                    : Results.Ok(new SubmissionResponse(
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

        try
        {
            return await action(staffId);
        }
        catch (UnauthorizedAccessException)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (KeyNotFoundException)
        {
            return Results.NotFound();
        }
    }

    private static TaskSubmissionReviewResponse ToResponse(TaskSubmissionReviewLists lists)
    {
        var counters = SubmissionReviewCounters.FromLists(lists);

        static ReviewEntryResponse Entry(SubmissionReviewEntry e) => new(
            e.Student.MemberId,
            e.Student.FullName,
            e.ValidSubmission?.SubmissionId,
            e.ValidSubmission?.ContentUrl,
            e.ValidSubmission?.SubmittedAt,
            e.ValidSubmission?.Status.ToString());

        return new TaskSubmissionReviewResponse(
            lists.TaskId,
            new ReviewCountsResponse(counters.WithoutSubmission, counters.Unreviewed, counters.Reviewed),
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

/// <summary>Red pregleda; za studenta bez predaje polja predaje su null (nema fiktivnog rada).</summary>
public sealed record ReviewEntryResponse(
    Guid StudentId,
    string FullName,
    Guid? SubmissionId,
    string? ContentUrl,
    DateTime? SubmittedAt,
    string? Status);

public sealed record TaskSubmissionReviewResponse(
    Guid TaskId,
    ReviewCountsResponse Counts,
    IReadOnlyList<ReviewEntryResponse> WithoutSubmission,
    IReadOnlyList<ReviewEntryResponse> Unreviewed,
    IReadOnlyList<ReviewEntryResponse> Reviewed);

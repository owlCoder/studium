using Application.Reviews;
using Application.Submissions;
using Domain;
using Domain.Reviews;
using Domain.Results;

namespace Infrastructure.Reviews;

/// <summary>
/// Adapter ST-014 → ST-013: stanje pregleda predaje čita se iz objavljenih pregleda (<see cref="IReviewRepository"/>).
/// Nacrt se ne računa, jer student još nije dobio povratnu informaciju; takva predaja ostaje nepregledana.
/// Privremeno: stanja upisana u memorijsko skladište ST-013 (demo podaci) važe dok za predaju
/// ne postoji objavljen pregled. Kad demo pređe na ST-014 evidenciju, <c>fallback</c> se uklanja.
/// </summary>
public sealed class PublishedReviewStatusReader : IReviewStatusReader
{
    private readonly IReviewRepository _reviews;
    private readonly IReviewStatusReader? _fallback;

    public PublishedReviewStatusReader(IReviewRepository reviews, IReviewStatusReader? fallback = null)
    {
        _reviews = reviews ?? throw new ArgumentNullException(nameof(reviews));
        _fallback = fallback;
    }

    public async Task<Result<IReadOnlyDictionary<Guid, SubmissionStatus>>> GetStatusesAsync(
        IReadOnlyCollection<Guid> submissionIds)
    {
        var result = new Dictionary<Guid, SubmissionStatus>();
        if (submissionIds is null || submissionIds.Count == 0)
            return Result<IReadOnlyDictionary<Guid, SubmissionStatus>>.Success(result);

        if (_fallback is not null)
        {
            var fallback = await _fallback.GetStatusesAsync(submissionIds);
            if (!fallback.IsSuccess)
                return fallback;

            foreach (var (id, status) in fallback.Value)
                result[id] = status;
        }

        foreach (var submissionId in submissionIds.Distinct())
        {
            var pregled = await _reviews.GetByRadIdAsync(submissionId);
            if (pregled is not { State: ReviewState.Objavljen, Outcome: { } outcome })
                continue;

            if (!TryMap(outcome, out var status))
                return Result<IReadOnlyDictionary<Guid, SubmissionStatus>>.Failure(SubmissionReviewErrors.UnknownReviewOutcome);

            result[submissionId] = status;
        }

        return Result<IReadOnlyDictionary<Guid, SubmissionStatus>>.Success(result);
    }

    private static bool TryMap(ReviewOutcome outcome, out SubmissionStatus status)
    {
        switch (outcome)
        {
            case ReviewOutcome.Prihvacen:
                status = SubmissionStatus.Accepted;
                return true;
            case ReviewOutcome.PotrebnaDorada:
                status = SubmissionStatus.NeedsRevision;
                return true;
            default:
                status = default;
                return false;
        }
    }
}

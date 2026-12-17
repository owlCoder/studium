using Application.Reviews;
using Application.Submissions;
using Domain;
using Domain.Reviews;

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

    public async Task<IReadOnlyDictionary<Guid, SubmissionStatus>> GetStatusesAsync(
        IReadOnlyCollection<Guid> submissionIds)
    {
        ArgumentNullException.ThrowIfNull(submissionIds);

        var result = _fallback is null
            ? new Dictionary<Guid, SubmissionStatus>()
            : new Dictionary<Guid, SubmissionStatus>(await _fallback.GetStatusesAsync(submissionIds));

        foreach (var submissionId in submissionIds.Distinct())
        {
            var pregled = await _reviews.GetByRadIdAsync(submissionId);
            if (pregled is { State: ReviewState.Objavljen, Outcome: { } outcome })
                result[submissionId] = Map(outcome);
        }

        return result;
    }

    private static SubmissionStatus Map(ReviewOutcome outcome) => outcome switch
    {
        ReviewOutcome.Prihvacen => SubmissionStatus.Accepted,
        ReviewOutcome.PotrebnaDorada => SubmissionStatus.NeedsRevision,
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Nepoznat ishod pregleda.")
    };
}

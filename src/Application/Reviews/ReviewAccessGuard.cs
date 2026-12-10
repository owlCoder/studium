using Application.Submissions;
using Domain.Reviews;
using Domain.Results;

namespace Application.Reviews;

/// <summary>
/// ST-014: ko sme da piše i čita pregled predaje. Pregled (<c>RadId</c>) se odnosi na konkretnu
/// predaju; iz predaje se čita zadatak, a iz zadatka izvođenje. Pisati i objaviti pregled sme samo
/// nastavno osoblje angažovano na tom izvođenju (isto pravilo kao uvid u predaje, ST-013).
/// Objavljen pregled vidi i student vlasnik predaje. Identitet je uvek korisnik iz sesije.
/// Odbijanje se vraća kao <see cref="ReviewErrors.NotFound"/> (predaja ili zadatak ne postoje)
/// ili <see cref="ReviewErrors.Forbidden"/> (predaja postoji, ali korisnik nema pravo nad njom).
/// </summary>
public sealed class ReviewAccessGuard
{
    private readonly ISubmittedWorkReader _submissions;
    private readonly IReviewTaskReader _tasks;
    private readonly IStaffAccessChecker _staff;

    public ReviewAccessGuard(ISubmittedWorkReader submissions, IReviewTaskReader tasks, IStaffAccessChecker staff)
    {
        _submissions = submissions ?? throw new ArgumentNullException(nameof(submissions));
        _tasks = tasks ?? throw new ArgumentNullException(nameof(tasks));
        _staff = staff ?? throw new ArgumentNullException(nameof(staff));
    }

    /// <summary>Sme li korisnik da sačuva, izmeni ili objavi pregled predaje.</summary>
    public async Task<Result> CanReviewAsync(Guid userId, Guid submissionId, CancellationToken cancellationToken = default)
    {
        var (work, offeringId) = await FindAsync(submissionId);
        if (work is null)
            return Result.Failure(ReviewErrors.NotFound);

        return await _staff.IsStaffAssignedToOfferingAsync(userId, offeringId, cancellationToken)
            ? Result.Success()
            : Result.Failure(ReviewErrors.Forbidden);
    }

    /// <summary>Sme li korisnik da vidi objavljen pregled: student vlasnik predaje ili angažovano osoblje.</summary>
    public async Task<Result> CanViewPublishedAsync(Guid userId, Guid submissionId, CancellationToken cancellationToken = default)
    {
        var (work, offeringId) = await FindAsync(submissionId);
        if (work is null)
            return Result.Failure(ReviewErrors.NotFound);

        if (userId != Guid.Empty && work.StudentId == userId)
            return Result.Success();

        return await _staff.IsStaffAssignedToOfferingAsync(userId, offeringId, cancellationToken)
            ? Result.Success()
            : Result.Failure(ReviewErrors.Forbidden);
    }

    private async Task<(SubmittedWork? Work, Guid OfferingId)> FindAsync(Guid submissionId)
    {
        if (submissionId == Guid.Empty)
            return (null, Guid.Empty);

        var work = await _submissions.FindAsync(submissionId);
        if (work is null)
            return (null, Guid.Empty);

        var task = await _tasks.FindAsync(work.TaskId);
        return task is null ? (null, Guid.Empty) : (work, task.OfferingId);
    }
}

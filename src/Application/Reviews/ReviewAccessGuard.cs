using Application.Submissions;

namespace Application.Reviews;

/// <summary>Ishod provere pristupa pregledu konkretne predaje.</summary>
public enum ReviewAccess
{
    Allowed,
    /// <summary>Predaja ili njen zadatak ne postoje.</summary>
    NotFound,
    /// <summary>Predaja postoji, ali prijavljeni korisnik nema pravo nad njom.</summary>
    Forbidden
}

/// <summary>
/// ST-014: ko sme da piše i čita pregled predaje. Pregled (<c>RadId</c>) se odnosi na konkretnu
/// predaju; iz predaje se čita zadatak, a iz zadatka izvođenje. Pisati i objaviti pregled sme samo
/// nastavno osoblje angažovano na tom izvođenju (isto pravilo kao uvid u predaje, ST-013).
/// Objavljen pregled vidi i student vlasnik predaje. Identitet je uvek korisnik iz sesije.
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
    public async Task<ReviewAccess> CanReviewAsync(Guid userId, Guid submissionId, CancellationToken cancellationToken = default)
    {
        var (work, offeringId) = await FindAsync(submissionId);
        if (work is null)
            return ReviewAccess.NotFound;

        return await _staff.IsStaffAssignedToOfferingAsync(userId, offeringId, cancellationToken)
            ? ReviewAccess.Allowed
            : ReviewAccess.Forbidden;
    }

    /// <summary>Sme li korisnik da vidi objavljen pregled: student vlasnik predaje ili angažovano osoblje.</summary>
    public async Task<ReviewAccess> CanViewPublishedAsync(Guid userId, Guid submissionId, CancellationToken cancellationToken = default)
    {
        var (work, offeringId) = await FindAsync(submissionId);
        if (work is null)
            return ReviewAccess.NotFound;

        if (userId != Guid.Empty && work.StudentId == userId)
            return ReviewAccess.Allowed;

        return await _staff.IsStaffAssignedToOfferingAsync(userId, offeringId, cancellationToken)
            ? ReviewAccess.Allowed
            : ReviewAccess.Forbidden;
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

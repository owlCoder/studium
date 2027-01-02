namespace Application.Submissions;

using Domain;
using Domain.Results;

/// <summary>Zadatak i izvođenje kome pripada, koliko je potrebno za pregled (ST-013).</summary>
public sealed record ReviewTask(Guid TaskId, Guid OfferingId, string Title);

/// <summary>Evidentirana predaja, bez stanja pregleda: stanje vodi ST-014.</summary>
public sealed record SubmittedWork(
    Guid SubmissionId,
    Guid TaskId,
    Guid StudentId,
    string ContentUrl,
    DateTimeOffset SubmittedAt);

/// <summary>Čita zadatak (ST-011). Vraća null ako ne postoji.</summary>
public interface IReviewTaskReader
{
    Task<ReviewTask?> FindAsync(Guid taskId);
}

/// <summary>Čita studente sa aktivnim članstvom na konkretnom izvođenju (ST-006).</summary>
public interface IOfferingStudentReader
{
    Task<IReadOnlyList<MemberContract>> ListActiveStudentsAsync(Guid offeringId);
}

/// <summary>Čita evidentirane predaje (ST-012).</summary>
public interface ISubmittedWorkReader
{
    Task<IReadOnlyList<SubmittedWork>> ListForTaskAsync(Guid taskId);

    Task<SubmittedWork?> FindAsync(Guid submissionId);
}

/// <summary>
/// Čita stanje pregleda po konkretnoj predaji (ST-014).
/// Predaja koje nema u rezultatu smatra se nepregledanom.
/// Stanje koje adapter ne ume da prevede vraća se kao greška
/// (<see cref="SubmissionReviewErrors.UnknownReviewOutcome"/>), a ne kao izuzetak.
/// </summary>
public interface IReviewStatusReader
{
    Task<Result<IReadOnlyDictionary<Guid, SubmissionStatus>>> GetStatusesAsync(
        IReadOnlyCollection<Guid> submissionIds);
}

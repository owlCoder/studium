using Domain.Results;
using Domain.Submissions;

namespace Application.Submissions;

/// <summary>
/// Čuva i čita predaje individualnog rada (ST-012).
/// </summary>
public interface ISubmissionRepository
{
    Task<Result> AddAsync(Submission? submission);

    /// <summary>
    /// Vraća predaju koja je trenutno važeća za ovaj zadatak i studenta, ili null
    /// ako takva predaja ne postoji. Posle zamene vraća novu važeću predaju.
    /// </summary>
    Task<Submission?> FindCurrentAsync(Guid assignmentId, Guid studentId);

    /// <summary>
    /// Zamena predatog rada (ST-012): nova predaja postaje važeća umesto trenutne.
    /// Ako zamena ne uspe, trenutna predaja ostaje važeća i ništa se ne menja.
    /// </summary>
    Task<Result> ReplaceAsync(Submission? current, Submission? replacement);
}

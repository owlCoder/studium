using System.Collections.Concurrent;
using Application.Submissions;
using Domain.Results;
using Domain.Submissions;

namespace Infrastructure.Submissions;

public sealed class InMemorySubmissionRepository : ISubmissionRepository
{
    private readonly ConcurrentDictionary<(Guid AssignmentId, Guid StudentId), Submission> _submissions = new();

    public Task<Result> AddAsync(Submission? submission)
    {
        if (submission is null)
            return Task.FromResult(Result.Failure(new("MissingSubmission", "Predaja mora biti zadata.")));

        var key = (submission.AssignmentId, submission.StudentId);
        // Zamena predaje zahteva poseban tok. Dodavanje ne sme da prepiše važeću predaju.
        return Task.FromResult(_submissions.TryAdd(key, submission)
            ? Result.Success()
            : Result.Failure(new("DuplicateSubmission", "Za ovaj zadatak i studenta već postoji važeća predaja.")));
    }

    public Task<Submission?> FindCurrentAsync(Guid assignmentId, Guid studentId)
    {
        return Task.FromResult(_submissions.GetValueOrDefault((assignmentId, studentId)));
    }

    public Task<Result> ReplaceAsync(Submission? current, Submission? replacement)
    {
        // 1. Moramo imati i staru i novu predaju.
        if (current == null || replacement == null)
        {
            Result missing = Result.Failure(new Error("MissingSubmission", "Predaja mora biti zadata."));
            return Task.FromResult(missing);
        }

        // 2. Nova predaja mora biti za isti zadatak i istog studenta kao stara.
        if (current.AssignmentId != replacement.AssignmentId || current.StudentId != replacement.StudentId)
        {
            Result mismatch = Result.Failure(new Error("SubmissionMismatch", "Nova predaja mora biti za isti zadatak i istog studenta."));
            return Task.FromResult(mismatch);
        }

        // 3. Proveravamo da je stara predaja i dalje ona koja je sačuvana kao važeća.
        //    Ako nije, ništa ne menjamo i prethodna predaja ostaje važeća.
        var key = (current.AssignmentId, current.StudentId);
        Submission? stored = _submissions.GetValueOrDefault(key);
        if (stored != current)
        {
            Result notCurrent = Result.Failure(new Error("SubmissionNotCurrent", "Predaja koja se menja više nije važeća."));
            return Task.FromResult(notCurrent);
        }

        // 4. Na isto mesto upisujemo novu predaju.
        //    Za par zadatak i student uvek postoji samo jedan zapis, pa je važeća predaja uvek jedna.
        _submissions[key] = replacement;
        return Task.FromResult(Result.Success());
    }
}

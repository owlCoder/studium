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
}

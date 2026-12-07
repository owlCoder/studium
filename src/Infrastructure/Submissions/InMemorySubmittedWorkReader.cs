using Application.Submissions;
using Domain.Submissions;

namespace Infrastructure.Submissions;

public sealed class InMemorySubmittedWorkReader : ISubmittedWorkReader
{
    private readonly List<Submission> _submissions = new();

    public void Save(Submission submission)
    {
        ArgumentNullException.ThrowIfNull(submission);

        // Ako student već ima predaju za isti zadatak, zamenjuje se novom (važećom).
        _submissions.RemoveAll(s =>
            s.AssignmentId == submission.AssignmentId &&
            s.StudentId == submission.StudentId);

        _submissions.Add(submission);
    }

    public Task<IReadOnlyList<SubmittedWork>> ListForTaskAsync(Guid taskId)
    {
        var validWorks = _submissions
            .Where(s => s.AssignmentId == taskId)
            .GroupBy(s => s.StudentId)
            .Select(g => g.OrderByDescending(s => s.SubmittedAt).First())
            .Select(MapToSubmittedWork)
            .ToList();

        return Task.FromResult<IReadOnlyList<SubmittedWork>>(validWorks);
    }

    public Task<SubmittedWork?> FindAsync(Guid submissionId)
    {
        var submission = _submissions.FirstOrDefault(s => s.Id == submissionId);
        return Task.FromResult(submission is null ? null : MapToSubmittedWork(submission));
    }

    private static SubmittedWork MapToSubmittedWork(Submission submission)
    {
        var contentSummary = !string.IsNullOrWhiteSpace(submission.Text)
            ? submission.Text
            : submission.Attachments.FirstOrDefault()?.FileName ?? string.Empty;

        return new SubmittedWork(
            submission.Id,
            submission.AssignmentId,
            submission.StudentId,
            contentSummary,
            submission.SubmittedAt);
    }
}
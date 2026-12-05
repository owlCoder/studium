namespace Application.Submissions;

using Domain;

/// <summary>
/// ST-013: pregled pristiglih radova nad izvornim evidencijama.
/// Spisak i brojači uvek nastaju iz istih listi (TaskSubmissionReviewClassifier).
/// </summary>
public sealed class SubmissionOverviewService : ISubmissionOverviewService
{
    private readonly IReviewTaskReader _tasks;
    private readonly IOfferingStudentReader _students;
    private readonly ISubmittedWorkReader _submissions;
    private readonly IReviewStatusReader _statuses;
    private readonly IStaffAccessChecker _staffAccess;

    public SubmissionOverviewService(
        IReviewTaskReader tasks,
        IOfferingStudentReader students,
        ISubmittedWorkReader submissions,
        IReviewStatusReader statuses,
        IStaffAccessChecker staffAccess)
    {
        _tasks = tasks ?? throw new ArgumentNullException(nameof(tasks));
        _students = students ?? throw new ArgumentNullException(nameof(students));
        _submissions = submissions ?? throw new ArgumentNullException(nameof(submissions));
        _statuses = statuses ?? throw new ArgumentNullException(nameof(statuses));
        _staffAccess = staffAccess ?? throw new ArgumentNullException(nameof(staffAccess));
    }

    /// <returns>Predaju, ili null ako predaja ne postoji.</returns>
    public async Task<SubmissionOverviewDto?> GetSubmissionOverviewAsync(
        Guid submissionId, Guid requestingMemberId)
    {
        var work = await _submissions.FindAsync(submissionId);
        if (work is null)
            return null;

        var task = await GetAuthorizedTaskAsync(work.TaskId, requestingMemberId);
        var students = await _students.ListActiveStudentsAsync(task.OfferingId);
        var submission = (await WithStatusesAsync(new[] { work })).Single();

        return ToOverview(task, submission,
            students.FirstOrDefault(s => s.MemberId == work.StudentId)?.FullName);
    }

    public async Task<IReadOnlyList<SubmissionOverviewDto>> GetSubmissionsForTaskAsync(
        Guid taskId, Guid requestingMemberId)
    {
        var (task, lists) = await LoadAsync(taskId, requestingMemberId);

        return lists.Unreviewed
            .Concat(lists.Reviewed)
            .Select(e => ToOverview(task, e.ValidSubmission!, e.Student.FullName))
            .ToList();
    }

    public async Task<SubmissionStatusCountsDto> GetStatusCountsForTaskAsync(
        Guid taskId, Guid requestingMemberId)
    {
        var (_, lists) = await LoadAsync(taskId, requestingMemberId);
        var counters = SubmissionReviewCounters.FromLists(lists);

        int CountReviewed(SubmissionStatus status) =>
            lists.Reviewed.Count(e => e.ValidSubmission!.Status == status);

        return new SubmissionStatusCountsDto(
            WithoutSubmissionCount: counters.WithoutSubmission,
            UnreviewedCount: counters.Unreviewed,
            ReviewedCount: counters.Reviewed,
            TotalCount: counters.Unreviewed + counters.Reviewed,
            PendingCount: counters.Unreviewed,
            AcceptedCount: CountReviewed(SubmissionStatus.Accepted),
            RejectedCount: CountReviewed(SubmissionStatus.Rejected),
            NeedsRevisionCount: CountReviewed(SubmissionStatus.NeedsRevision));
    }

    public async Task<TaskSubmissionReviewLists> GetTaskSubmissionReviewAsync(
        Guid taskId, Guid requestingMemberId)
    {
        var (_, lists) = await LoadAsync(taskId, requestingMemberId);
        return lists;
    }

    private async Task<(ReviewTask Task, TaskSubmissionReviewLists Lists)> LoadAsync(
        Guid taskId, Guid requestingMemberId)
    {
        var task = await GetAuthorizedTaskAsync(taskId, requestingMemberId);
        var students = await _students.ListActiveStudentsAsync(task.OfferingId);
        var works = await _submissions.ListForTaskAsync(task.TaskId);
        var submissions = await WithStatusesAsync(works);

        return (task, TaskSubmissionReviewClassifier.Classify(task.TaskId, students, submissions));
    }

    private async Task<ReviewTask> GetAuthorizedTaskAsync(Guid taskId, Guid requestingMemberId)
    {
        var task = await _tasks.FindAsync(taskId)
            ?? throw new KeyNotFoundException("Zadatak nije pronađen.");

        // Pravo se proverava nad konkretnim izvođenjem, pre čitanja spiska studenata i stanja pregleda.
        if (!await _staffAccess.IsStaffAssignedToOfferingAsync(requestingMemberId, task.OfferingId))
            throw new UnauthorizedAccessException("Nemate pravo pristupa predajama ovog zadatka.");

        return task;
    }

    private async Task<IReadOnlyList<SubmissionContract>> WithStatusesAsync(
        IReadOnlyCollection<SubmittedWork> works)
    {
        var statuses = await _statuses.GetStatusesAsync(works.Select(w => w.SubmissionId).ToArray());

        return works
            .Select(w => new SubmissionContract(
                w.SubmissionId,
                w.TaskId,
                w.StudentId,
                w.ContentUrl,
                w.SubmittedAt.UtcDateTime,
                statuses.TryGetValue(w.SubmissionId, out var status) ? status : SubmissionStatus.Pending))
            .ToList();
    }

    private static SubmissionOverviewDto ToOverview(
        ReviewTask task, SubmissionContract submission, string? studentName) =>
        new(
            submission.SubmissionId,
            task.Title,
            studentName ?? "Nepoznat član",
            submission.ContentUrl,
            submission.SubmittedAt,
            submission.Status);
}

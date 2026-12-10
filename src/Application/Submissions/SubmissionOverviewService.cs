namespace Application.Submissions;

using Application.Access;
using Domain;
using Domain.Results;

public sealed class SubmissionOverviewService : ISubmissionOverviewService
{
    private readonly IReviewTaskReader _tasks;
    private readonly IOfferingStudentReader _students;
    private readonly ISubmittedWorkReader _submissions;
    private readonly IReviewStatusReader _statuses;
    private readonly SubmissionAccessPolicy _accessPolicy;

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
        _accessPolicy = new SubmissionAccessPolicy(staffAccess);
    }

    public async Task<SubmissionOverviewDto?> GetSubmissionOverviewAsync(
        Guid submissionId, Guid requestingMemberId)
    {
        return await GetSubmissionOverviewAsync(submissionId, requestingMemberId, UserRole.Teacher);
    }

    public async Task<SubmissionOverviewDto?> GetSubmissionOverviewAsync(
        Guid submissionId, Guid requestingMemberId, UserRole role, CancellationToken cancellationToken = default)
    {
        var work = await _submissions.FindAsync(submissionId);
        if (work is null)
            return null;

        var task = await GetAuthorizedTaskForOpenAsync(
            work.TaskId, work.StudentId, requestingMemberId, role, cancellationToken);
        var students = await _students.ListActiveStudentsAsync(task.OfferingId);
        var submission = (await WithStatusesAsync(new[] { work })).Single();

        return ToOverview(task, submission,
            students.FirstOrDefault(s => s.MemberId == work.StudentId)?.FullName);
    }

    public async Task<IReadOnlyList<SubmissionOverviewDto>> GetSubmissionsForTaskAsync(
        Guid taskId, Guid requestingMemberId)
    {
        return await GetSubmissionsForTaskAsync(taskId, requestingMemberId, UserRole.Teacher);
    }

    public async Task<IReadOnlyList<SubmissionOverviewDto>> GetSubmissionsForTaskAsync(
        Guid taskId, Guid requestingMemberId, UserRole role, CancellationToken cancellationToken = default)
    {
        var (task, lists) = await LoadAsync(taskId, requestingMemberId, role, cancellationToken);

        return lists.Unreviewed
            .Concat(lists.Reviewed)
            .Select(e => ToOverview(task, e.ValidSubmission!, e.Student.FullName))
            .ToList();
    }

    public async Task<SubmissionStatusCountsDto> GetStatusCountsForTaskAsync(
        Guid taskId, Guid requestingMemberId)
    {
        return await GetStatusCountsForTaskAsync(taskId, requestingMemberId, UserRole.Teacher);
    }

    public async Task<SubmissionStatusCountsDto> GetStatusCountsForTaskAsync(
        Guid taskId, Guid requestingMemberId, UserRole role, CancellationToken cancellationToken = default)
    {
        var (_, lists) = await LoadAsync(taskId, requestingMemberId, role, cancellationToken);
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

    public async Task<Result<TaskSubmissionReviewLists>> GetTaskSubmissionReviewAsync(
        Guid taskId, Guid requestingMemberId)
    {
        return await GetTaskSubmissionReviewAsync(
            taskId, requestingMemberId, UserRole.Teacher);
    }

    public async Task<Result<TaskSubmissionReviewLists>> GetTaskSubmissionReviewAsync(
        Guid taskId, Guid requestingMemberId, UserRole role,
        CancellationToken cancellationToken = default)
    {
        if (requestingMemberId == Guid.Empty)
            return Result<TaskSubmissionReviewLists>.Failure(
                new Error("Forbidden", "Korisnik nije prijavljen."));

        var task = await _tasks.FindAsync(taskId);

        if (task is null)
            return Result<TaskSubmissionReviewLists>.Failure(
                new Error("NotFound", "Zadatak nije pronađen."));

        var user = new UserContext(requestingMemberId, role);

        if (!await _accessPolicy.CanViewOverviewAsync(
            user, task.OfferingId, cancellationToken))
            return Result<TaskSubmissionReviewLists>.Failure(
                new Error("Forbidden", "Nemate pravo pristupa."));

        return Result<TaskSubmissionReviewLists>.Success(
            await LoadListsAsync(task));
    }

    private async Task<(ReviewTask Task, TaskSubmissionReviewLists Lists)> LoadAsync(
        Guid taskId, Guid requestingMemberId, UserRole role,
        CancellationToken cancellationToken)
    {
        var task = await GetAuthorizedTaskForOverviewAsync(
            taskId, requestingMemberId, role, cancellationToken);

        return (task, await LoadListsAsync(task));
    }

    private async Task<TaskSubmissionReviewLists> LoadListsAsync(ReviewTask task)
    {
        var students = await _students.ListActiveStudentsAsync(task.OfferingId);
        var works = await _submissions.ListForTaskAsync(task.TaskId);
        var submissions = await WithStatusesAsync(works);

        return TaskSubmissionReviewClassifier.Classify(
            task.TaskId, students, submissions);
    }

    private async Task<ReviewTask> GetAuthorizedTaskForOpenAsync(
        Guid taskId, Guid submissionOwnerId, Guid requestingMemberId, UserRole role, CancellationToken cancellationToken)
    {
        if (requestingMemberId == Guid.Empty)
            throw new UnauthorizedAccessException(SubmissionAccessPolicy.UnauthenticatedError.Message);

        var task = await _tasks.FindAsync(taskId)
            ?? throw new KeyNotFoundException("Zadatak nije pronađen.");

        var user = new UserContext(requestingMemberId, role);
        var access = await _accessPolicy.CheckCanOpenSubmissionAsync(user, submissionOwnerId, task.OfferingId, cancellationToken);
        if (!access.IsSuccess)
            throw new UnauthorizedAccessException(access.Error.Message);

        return task;
    }

    private async Task<ReviewTask> GetAuthorizedTaskForOverviewAsync(
        Guid taskId, Guid requestingMemberId, UserRole role, CancellationToken cancellationToken)
    {
        if (requestingMemberId == Guid.Empty)
            throw new UnauthorizedAccessException(SubmissionAccessPolicy.UnauthenticatedError.Message);

        var task = await _tasks.FindAsync(taskId)
            ?? throw new KeyNotFoundException("Zadatak nije pronađen.");

        var user = new UserContext(requestingMemberId, role);
        var access = await _accessPolicy.CheckCanViewOverviewAsync(user, task.OfferingId, cancellationToken);
        if (!access.IsSuccess)
            throw new UnauthorizedAccessException(access.Error.Message);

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
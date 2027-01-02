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

    public Task<Result<SubmissionOverviewDto>> GetSubmissionOverviewAsync(
        Guid submissionId, Guid requestingMemberId) =>
        GetSubmissionOverviewAsync(submissionId, requestingMemberId, UserRole.Teacher);

    public async Task<Result<SubmissionOverviewDto>> GetSubmissionOverviewAsync(
        Guid submissionId, Guid requestingMemberId, UserRole role, CancellationToken cancellationToken = default)
    {
        var work = await _submissions.FindAsync(submissionId);
        if (work is null)
            return Result<SubmissionOverviewDto>.Failure(SubmissionReviewErrors.SubmissionNotFound);

        var authorized = await GetAuthorizedTaskForOpenAsync(
            work.TaskId, work.StudentId, requestingMemberId, role, cancellationToken);
        if (!authorized.IsSuccess)
            return Result<SubmissionOverviewDto>.Failure(authorized.Error);

        var task = authorized.Value;
        var withStatus = await WithStatusesAsync(new[] { work });
        if (!withStatus.IsSuccess)
            return Result<SubmissionOverviewDto>.Failure(withStatus.Error);

        var students = await _students.ListActiveStudentsAsync(task.OfferingId);
        var submission = withStatus.Value.Single();

        return Result<SubmissionOverviewDto>.Success(ToOverview(task, submission,
            students.FirstOrDefault(s => s.MemberId == work.StudentId)?.FullName));
    }

    public Task<Result<IReadOnlyList<SubmissionOverviewDto>>> GetSubmissionsForTaskAsync(
        Guid taskId, Guid requestingMemberId) =>
        GetSubmissionsForTaskAsync(taskId, requestingMemberId, UserRole.Teacher);

    public async Task<Result<IReadOnlyList<SubmissionOverviewDto>>> GetSubmissionsForTaskAsync(
        Guid taskId, Guid requestingMemberId, UserRole role, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadAsync(taskId, requestingMemberId, role, cancellationToken);
        if (!loaded.IsSuccess)
            return Result<IReadOnlyList<SubmissionOverviewDto>>.Failure(loaded.Error);

        var (task, lists) = loaded.Value;
        IReadOnlyList<SubmissionOverviewDto> submissions = lists.Unreviewed
            .Concat(lists.Reviewed)
            .Select(e => ToOverview(task, e.ValidSubmission!, e.Student.FullName))
            .ToList();

        return Result<IReadOnlyList<SubmissionOverviewDto>>.Success(submissions);
    }

    public Task<Result<SubmissionStatusCountsDto>> GetStatusCountsForTaskAsync(
        Guid taskId, Guid requestingMemberId) =>
        GetStatusCountsForTaskAsync(taskId, requestingMemberId, UserRole.Teacher);

    public async Task<Result<SubmissionStatusCountsDto>> GetStatusCountsForTaskAsync(
        Guid taskId, Guid requestingMemberId, UserRole role, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadAsync(taskId, requestingMemberId, role, cancellationToken);
        if (!loaded.IsSuccess)
            return Result<SubmissionStatusCountsDto>.Failure(loaded.Error);

        var lists = loaded.Value.Lists;
        var counters = SubmissionReviewCounters.FromLists(lists);

        int CountReviewed(SubmissionStatus status) =>
            lists.Reviewed.Count(e => e.ValidSubmission!.Status == status);

        return Result<SubmissionStatusCountsDto>.Success(new SubmissionStatusCountsDto(
            WithoutSubmissionCount: counters.WithoutSubmission,
            UnreviewedCount: counters.Unreviewed,
            ReviewedCount: counters.Reviewed,
            TotalCount: counters.Unreviewed + counters.Reviewed,
            PendingCount: counters.Unreviewed,
            AcceptedCount: CountReviewed(SubmissionStatus.Accepted),
            RejectedCount: CountReviewed(SubmissionStatus.Rejected),
            NeedsRevisionCount: CountReviewed(SubmissionStatus.NeedsRevision)));
    }

    public Task<Result<TaskSubmissionReviewLists>> GetTaskSubmissionReviewAsync(
        Guid taskId, Guid requestingMemberId) =>
        GetTaskSubmissionReviewAsync(taskId, requestingMemberId, UserRole.Teacher);

    public async Task<Result<TaskSubmissionReviewLists>> GetTaskSubmissionReviewAsync(
        Guid taskId, Guid requestingMemberId, UserRole role, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadAsync(taskId, requestingMemberId, role, cancellationToken);
        return loaded.IsSuccess
            ? Result<TaskSubmissionReviewLists>.Success(loaded.Value.Lists)
            : Result<TaskSubmissionReviewLists>.Failure(loaded.Error);
    }

    /// <summary>Provera prava pa jedno čitanje: liste i brojači uvek dolaze iz istih podataka.</summary>
    private async Task<Result<(ReviewTask Task, TaskSubmissionReviewLists Lists)>> LoadAsync(
        Guid taskId, Guid requestingMemberId, UserRole role, CancellationToken cancellationToken)
    {
        var authorized = await GetAuthorizedTaskForOverviewAsync(taskId, requestingMemberId, role, cancellationToken);
        if (!authorized.IsSuccess)
            return Result<(ReviewTask, TaskSubmissionReviewLists)>.Failure(authorized.Error);

        var task = authorized.Value;
        var students = await _students.ListActiveStudentsAsync(task.OfferingId);
        var works = await _submissions.ListForTaskAsync(task.TaskId);
        var submissions = await WithStatusesAsync(works);
        if (!submissions.IsSuccess)
            return Result<(ReviewTask, TaskSubmissionReviewLists)>.Failure(submissions.Error);

        return Result<(ReviewTask, TaskSubmissionReviewLists)>.Success(
            (task, TaskSubmissionReviewClassifier.Classify(task.TaskId, students, submissions.Value)));
    }

    private async Task<Result<ReviewTask>> GetAuthorizedTaskForOpenAsync(
        Guid taskId, Guid submissionOwnerId, Guid requestingMemberId, UserRole role, CancellationToken cancellationToken)
    {
        if (requestingMemberId == Guid.Empty)
            return Result<ReviewTask>.Failure(SubmissionAccessPolicy.UnauthenticatedError);

        var task = await _tasks.FindAsync(taskId);
        if (task is null)
            return Result<ReviewTask>.Failure(SubmissionReviewErrors.TaskNotFound);

        var user = new UserContext(requestingMemberId, role);
        var access = await _accessPolicy.CheckCanOpenSubmissionAsync(user, submissionOwnerId, task.OfferingId, cancellationToken);

        return access.IsSuccess
            ? Result<ReviewTask>.Success(task)
            : Result<ReviewTask>.Failure(access.Error);
    }

    private async Task<Result<ReviewTask>> GetAuthorizedTaskForOverviewAsync(
        Guid taskId, Guid requestingMemberId, UserRole role, CancellationToken cancellationToken)
    {
        if (requestingMemberId == Guid.Empty)
            return Result<ReviewTask>.Failure(SubmissionAccessPolicy.UnauthenticatedError);

        var task = await _tasks.FindAsync(taskId);
        if (task is null)
            return Result<ReviewTask>.Failure(SubmissionReviewErrors.TaskNotFound);

        var user = new UserContext(requestingMemberId, role);
        var access = await _accessPolicy.CheckCanViewOverviewAsync(user, task.OfferingId, cancellationToken);

        return access.IsSuccess
            ? Result<ReviewTask>.Success(task)
            : Result<ReviewTask>.Failure(access.Error);
    }

    private async Task<Result<IReadOnlyList<SubmissionContract>>> WithStatusesAsync(
        IReadOnlyCollection<SubmittedWork> works)
    {
        var read = await _statuses.GetStatusesAsync(works.Select(w => w.SubmissionId).ToArray());
        if (!read.IsSuccess)
            return Result<IReadOnlyList<SubmissionContract>>.Failure(read.Error);

        var statuses = read.Value;
        IReadOnlyList<SubmissionContract> submissions = works
            .Select(w => new SubmissionContract(
                w.SubmissionId,
                w.TaskId,
                w.StudentId,
                w.ContentUrl,
                w.SubmittedAt.UtcDateTime,
                statuses.TryGetValue(w.SubmissionId, out var status) ? status : SubmissionStatus.Pending))
            .ToList();

        return Result<IReadOnlyList<SubmissionContract>>.Success(submissions);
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
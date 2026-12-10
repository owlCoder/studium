namespace Application;

using Domain;
using Domain.Results;

using Application.Submissions;

public interface ISubmissionOverviewService
{
    Task<SubmissionOverviewDto?> GetSubmissionOverviewAsync(Guid submissionId, Guid requestingMemberId);
    Task<IReadOnlyList<SubmissionOverviewDto>> GetSubmissionsForTaskAsync(Guid taskId, Guid requestingMemberId);
    Task<SubmissionStatusCountsDto> GetStatusCountsForTaskAsync(Guid taskId, Guid requestingMemberId);

    Task<Result<TaskSubmissionReviewLists>> GetTaskSubmissionReviewAsync(
    Guid taskId,
    Guid requestingMemberId);
}
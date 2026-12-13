namespace Application;

using Domain.Results;

using Application.Submissions;

/// <summary>
/// ST-013: pregled pristiglih radova. Sve operacije vraćaju <see cref="Result{T}"/>;
/// odbijen pristup i nepostojeći zapis su greške u rezultatu, a ne izuzeci
/// (šifre u <see cref="SubmissionAccessPolicy"/> i <see cref="SubmissionReviewErrors"/>).
/// </summary>
public interface ISubmissionOverviewService
{
    Task<Result<SubmissionOverviewDto>> GetSubmissionOverviewAsync(Guid submissionId, Guid requestingMemberId);
    Task<Result<IReadOnlyList<SubmissionOverviewDto>>> GetSubmissionsForTaskAsync(Guid taskId, Guid requestingMemberId);
    Task<Result<SubmissionStatusCountsDto>> GetStatusCountsForTaskAsync(Guid taskId, Guid requestingMemberId);
    Task<Result<TaskSubmissionReviewLists>> GetTaskSubmissionReviewAsync(Guid taskId, Guid requestingMemberId);
}

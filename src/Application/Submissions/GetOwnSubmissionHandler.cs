using Domain.Results;
using Domain.Submissions;

namespace Application.Submissions;

public sealed class GetOwnSubmissionHandler(ICurrentUser currentUser, ISubmissionRepository repository)
{
    public async Task<Result<Submission>> HandleAsync(Guid assignmentId)
    {
        if (assignmentId == Guid.Empty)
            return Result<Submission>.Failure(new("InvalidAssignmentId", "Identifikator zadatka nije ispravan."));

        var studentId = await currentUser.GetStudentIdAsync();
        if (studentId == Guid.Empty)
            return Result<Submission>.Failure(new("StudentIdentityRequired",
                "Za pregled predaje moraš biti prijavljen kao student."));

        var submission = await repository.FindCurrentAsync(assignmentId, studentId);
        if (submission is null || submission.StudentId != studentId || submission.AssignmentId != assignmentId)
            return Result<Submission>.Failure(new("SubmissionNotFound", "Nemaš predaju za ovaj zadatak."));

        return Result<Submission>.Success(submission);
    }
}

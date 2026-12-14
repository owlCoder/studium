using Application.Assignments;
using Application.Submissions;

namespace Infrastructure.Submissions;

public sealed class AssignmentReviewTaskReader : IReviewTaskReader
{
    private readonly IAssignmentRepository _assignmentRepository;

    public AssignmentReviewTaskReader(IAssignmentRepository assignmentRepository)
    {
        _assignmentRepository = assignmentRepository ?? throw new ArgumentNullException(nameof(assignmentRepository));
    }

    public async Task<ReviewTask?> FindAsync(Guid taskId)
    {
        var assignment = await _assignmentRepository.FindAsync(taskId);
        if (assignment is null)
            return null;

        return new ReviewTask(assignment.Id, assignment.CourseOfferingId, assignment.Title);
    }
}
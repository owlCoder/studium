using Application.Assignments;
using Application.Submissions;
using Domain.Assignments;

namespace Infrastructure.Submissions;

public sealed class SubmissionAssignmentReader(IAssignmentRepository repository) : IAssignmentReader
{
    public async Task<AssignmentInfo?> GetByIdAsync(Guid assignmentId)
    {
        var assignment = await repository.FindAsync(assignmentId);
        if (assignment is null)
            return null;

        // Nepoznato stanje se odbija; nema podrazumevanog Published.
        AssignmentState? state = assignment.Status switch
        {
            AssignmentStatus.Draft => AssignmentState.Draft,
            AssignmentStatus.Published => AssignmentState.Published,
            AssignmentStatus.Closed => AssignmentState.Closed,
            _ => null
        };

        return state is null ? null : new AssignmentInfo(
            assignment.CourseOfferingId, state.Value, assignment.Deadline);
    }
}

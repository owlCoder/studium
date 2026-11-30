using Application.Assignments;
using Application.Submissions;
using Domain.Assignments;

namespace Infrastructure.Assignments;

public sealed class AssignmentRepositoryReaderAdapter : IAssignmentReader
{
    private readonly IAssignmentRepository _repository;

    public AssignmentRepositoryReaderAdapter(IAssignmentRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public async Task<AssignmentInfo?> GetByIdAsync(Guid assignmentId)
    {
        var assignment = await _repository.FindAsync(assignmentId);
        if (assignment is null)
            return null;

        var state = assignment.Status switch
        {
            AssignmentStatus.Draft => AssignmentState.Draft,
            AssignmentStatus.Published => AssignmentState.Published,
            AssignmentStatus.Closed => AssignmentState.Closed,
            _ => throw new InvalidOperationException($"Nepoznato stanje zadatka: {assignment.Status}.")
        };

        var deadline = assignment.Deadline ?? DateTimeOffset.MinValue;
        return new AssignmentInfo(assignment.CourseOfferingId, state, deadline);
    }
}

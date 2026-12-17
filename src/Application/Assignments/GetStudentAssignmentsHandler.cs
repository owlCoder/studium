using Application.Access;
using Domain.Assignments;

namespace Application.Assignments;

public sealed class GetStudentAssignmentsHandler(
    IMembershipReader memberships,
    IStudentAssignmentReader reader,
    IAssignmentRepository repository)
{
    public async Task<IReadOnlyList<StudentAssignmentDto>?> ListAsync(
        Guid studentId, Guid offeringId, CancellationToken cancellationToken = default)
    {
        if (!await memberships.IsActiveStudentAsync(studentId, offeringId, cancellationToken))
            return null;

        var assignments = await reader.ListForOfferingAsync(offeringId, cancellationToken);
        return assignments
            .Where(assignment => CanView(assignment, offeringId))
            .OrderBy(assignment => assignment.Deadline)
            .ThenBy(assignment => assignment.Id)
            .Select(ToDto)
            .ToArray();
    }

    public async Task<StudentAssignmentDto?> GetAsync(
        Guid studentId, Guid offeringId, Guid assignmentId, CancellationToken cancellationToken = default)
    {
        if (assignmentId == Guid.Empty ||
            !await memberships.IsActiveStudentAsync(studentId, offeringId, cancellationToken))
            return null;

        var assignment = await repository.FindAsync(assignmentId, cancellationToken);
        return assignment is not null && CanView(assignment, offeringId) ? ToDto(assignment) : null;
    }

    private static bool CanView(Assignment assignment, Guid offeringId) =>
        assignment.CourseOfferingId == offeringId && assignment.IsVisibleToStudents();

    private static StudentAssignmentDto ToDto(Assignment assignment)
    {
        var description = assignment.CurrentDescription;
        return new(assignment.Id, assignment.Title, description.Text,
            assignment.Instructions, assignment.Deadline, assignment.Status, description.EditedAt);
    }
}

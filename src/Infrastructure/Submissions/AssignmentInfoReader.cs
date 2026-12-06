using Application.Assignments;
using Application.Submissions;
using Domain.Assignments;

namespace Infrastructure.Submissions;

/// <summary>
/// Adapter za predaju i zamenu rada (ST-012).
/// Zadatak čita iz evidencije zadataka tima ST-011 (IAssignmentRepository)
/// i vraća samo ono što predaji treba: izvođenje, stanje i rok.
/// </summary>
public class AssignmentInfoReader : IAssignmentReader
{
    private readonly IAssignmentRepository _assignments;

    public AssignmentInfoReader(IAssignmentRepository assignments)
    {
        _assignments = assignments;
    }

    public async Task<AssignmentInfo?> GetByIdAsync(Guid assignmentId)
    {
        Assignment? assignment = await _assignments.FindAsync(assignmentId);
        if (assignment == null)
        {
            return null;
        }

        // ST-011 za sada ima stanja Nacrt i Objavljen.
        AssignmentState state = AssignmentState.Draft;
        if (assignment.Status == AssignmentStatus.Published)
        {
            state = AssignmentState.Published;
        }

        // Objavljen zadatak uvek ima rok, jer ST-011 ne dozvoljava objavu bez roka.
        // Nacrt bez roka se odbija pre nego što se rok uopšte proverava.
        DateTimeOffset deadline = DateTimeOffset.MinValue;
        if (assignment.Deadline != null)
        {
            deadline = assignment.Deadline.Value;
        }

        return new AssignmentInfo(assignment.CourseOfferingId, state, deadline);
    }
}

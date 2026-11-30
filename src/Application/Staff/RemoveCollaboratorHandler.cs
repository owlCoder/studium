using Application.Academic;
using Domain.Academic;
using Domain.Staff;

namespace Application.Staff;

/// <summary>ST-005 (saradnici): odgovorni nastavnik uklanja nastavnika ili asistenta (soft delete).</summary>
public sealed class RemoveCollaboratorHandler
{
    private readonly ICourseOfferingRepository _offerings;
    private readonly ITeachingAssignmentRepository _assignments;
    private readonly ITeachingStaffQueries _staff;

    public RemoveCollaboratorHandler(
        ICourseOfferingRepository offerings,
        ITeachingAssignmentRepository assignments,
        ITeachingStaffQueries staff)
    {
        _offerings = offerings;
        _assignments = assignments;
        _staff = staff;
    }

    public async Task HandleAsync(
        RemoveCollaboratorCommand command,
        CancellationToken cancellationToken = default)
    {
        var offering = await _offerings.GetByIdAsync(command.OfferingId, cancellationToken)
            ?? throw new NotFoundException("Izvođenje ne postoji.");

        // Ovlašćenje se proverava nad konkretnim izvođenjem.
        if (!await _staff.IsResponsibleTeacherAsync(command.ActorId, command.OfferingId, cancellationToken))
        {
            throw new AccessDeniedException("Samo odgovorni nastavnik ovog izvođenja može uklanjati saradnike.");
        }

        if (offering.IsArchived || offering.State == OfferingState.Completed)
        {
            throw new InvalidOperationException("Završeno ili arhivirano izvođenje ne prima izmene.");
        }

        var assignment = await _assignments.GetActiveAsync(command.OfferingId, command.UserId, cancellationToken)
            ?? throw new NotFoundException("Saradnik nije angažovan na ovom izvođenju.");

        if (assignment.Responsibility == Responsibility.ResponsibleTeacher)
        {
            throw new InvalidOperationException("Odgovornog nastavnika uklanja administrator.");
        }

        // Soft delete: red se čuva (RemovedAt/RemovedBy), da autorstvo ranijih zapisa ostane.
        assignment.Remove(command.ActorId, DateTime.UtcNow);
        await _assignments.UpdateAsync(assignment, cancellationToken);
    }
}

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
    private readonly TimeProvider _time;

    public RemoveCollaboratorHandler(
        ICourseOfferingRepository offerings,
        ITeachingAssignmentRepository assignments,
        ITeachingStaffQueries staff,
        TimeProvider time)
    {
        _offerings = offerings;
        _assignments = assignments;
        _staff = staff;
        _time = time;
    }

    public async Task<StaffResult> HandleAsync(
        RemoveCollaboratorCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.ActorId == Guid.Empty || command.OfferingId == Guid.Empty || command.UserId == Guid.Empty)
        {
            return StaffResult.Failure(
                StaffErrorCode.InvalidInput, "Izvršilac, izvođenje i korisnik moraju biti zadati.");
        }

        var offering = await _offerings.GetByIdAsync(command.OfferingId, cancellationToken);
        if (offering is null)
        {
            return StaffResult.Failure(StaffErrorCode.NotFound, "Izvođenje ne postoji.");
        }

        // Ovlašćenje se proverava nad konkretnim izvođenjem.
        if (!await _staff.IsResponsibleTeacherAsync(command.ActorId, command.OfferingId, cancellationToken))
        {
            return StaffResult.Failure(
                StaffErrorCode.AccessDenied, "Samo odgovorni nastavnik ovog izvođenja može uklanjati saradnike.");
        }

        if (offering.IsArchived || offering.State == OfferingState.Completed)
        {
            return StaffResult.Failure(
                StaffErrorCode.BusinessRule, "Završeno ili arhivirano izvođenje ne prima izmene.");
        }

        var assignment = await _assignments.GetActiveAsync(command.OfferingId, command.UserId, cancellationToken);
        if (assignment is null)
        {
            return StaffResult.Failure(
                StaffErrorCode.NotFound, "Saradnik nije angažovan na ovom izvođenju.");
        }

        if (assignment.Responsibility == Responsibility.ResponsibleTeacher)
        {
            return StaffResult.Failure(
                StaffErrorCode.BusinessRule, "Odgovornog nastavnika uklanja administrator.");
        }

        // Sve provere su gore, pa Remove ne može da baci izuzetak.
        // Soft delete: red se čuva (RemovedAt/RemovedBy), da autorstvo ranijih zapisa ostane.
        assignment.Remove(command.ActorId, _time.GetUtcNow().UtcDateTime);

        if (!await _assignments.UpdateAsync(assignment, cancellationToken))
        {
            return StaffResult.Failure(
                StaffErrorCode.NotFound, "Saradnik nije angažovan na ovom izvođenju.");
        }

        return StaffResult.Success();
    }
}

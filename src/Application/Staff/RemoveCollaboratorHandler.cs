using Application.Academic;
using Domain.Academic;
using Domain.Common;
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

    public async Task<Result> HandleAsync(
        RemoveCollaboratorCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command is null)
        {
            return Result.Failure("Zahtev nije zadat.");
        }

        if (command.ActorId == Guid.Empty || command.OfferingId == Guid.Empty || command.UserId == Guid.Empty)
        {
            return Result.Failure("Izvršilac, izvođenje i korisnik moraju biti zadati.");
        }

        var offering = await _offerings.GetByIdAsync(command.OfferingId, cancellationToken);
        if (offering is null)
        {
            return Result.Failure("Izvođenje ne postoji.");
        }

        // Ovlašćenje se proverava nad konkretnim izvođenjem.
        if (!await _staff.IsResponsibleTeacherAsync(command.ActorId, command.OfferingId, cancellationToken))
        {
            return Result.Failure("Samo odgovorni nastavnik ovog izvođenja može uklanjati saradnike.");
        }

        if (offering.IsArchived || offering.State == OfferingState.Completed)
        {
            return Result.Failure("Završeno ili arhivirano izvođenje ne prima izmene.");
        }

        var assignment = await _assignments.GetActiveAsync(command.OfferingId, command.UserId, cancellationToken);
        if (assignment is null)
        {
            return Result.Failure("Saradnik nije angažovan na ovom izvođenju.");
        }

        if (assignment.Responsibility == Responsibility.ResponsibleTeacher)
        {
            return Result.Failure("Odgovornog nastavnika uklanja administrator.");
        }

        // Soft delete: red se čuva, ali sa upisanim ko (RemovedBy) i kada (RemovedAt) ga je uklonio,
        // da autorstvo ranijih zapisa ostane. Klasa je nepromenljiva, pa se red zamenjuje novim objektom.
        var removed = new TeachingAssignment(
            assignment.Id,
            assignment.OfferingId,
            assignment.UserId,
            assignment.Responsibility,
            command.ActorId,
            _time.GetUtcNow());

        if (!await _assignments.UpdateAsync(removed, cancellationToken))
        {
            return Result.Failure("Saradnik nije angažovan na ovom izvođenju.");
        }

        return Result.Success();
    }
}

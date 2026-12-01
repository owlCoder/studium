using Application.Academic;
using Application.Access;
using Domain.Academic;
using Domain.Staff;

namespace Application.Staff;

/// <summary>ST-005 (saradnici): odgovorni nastavnik dodaje nastavnika ili asistenta.</summary>
public sealed class AddCollaboratorHandler
{
    private readonly ICourseOfferingRepository _offerings;
    private readonly ITeachingAssignmentRepository _assignments;
    private readonly IUserDirectory _users;
    private readonly ITeachingStaffQueries _staff;

    public AddCollaboratorHandler(
        ICourseOfferingRepository offerings,
        ITeachingAssignmentRepository assignments,
        IUserDirectory users,
        ITeachingStaffQueries staff)
    {
        _offerings = offerings;
        _assignments = assignments;
        _users = users;
        _staff = staff;
    }

    public async Task<StaffResult<StaffMemberDto>> HandleAsync(
        AddCollaboratorCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.ActorId == Guid.Empty || command.OfferingId == Guid.Empty || command.UserId == Guid.Empty)
        {
            return StaffResult<StaffMemberDto>.Failure(
                StaffErrorCode.InvalidInput, "Izvršilac, izvođenje i korisnik moraju biti zadati.");
        }

        if (command.Responsibility == Responsibility.ResponsibleTeacher)
        {
            return StaffResult<StaffMemberDto>.Failure(
                StaffErrorCode.InvalidInput, "Odgovornog nastavnika dodeljuje administrator.");
        }

        var offering = await _offerings.GetByIdAsync(command.OfferingId, cancellationToken);
        if (offering is null)
        {
            return StaffResult<StaffMemberDto>.Failure(StaffErrorCode.NotFound, "Izvođenje ne postoji.");
        }

        // Ovlašćenje se proverava nad konkretnim izvođenjem, ne samo po ulozi.
        if (!await _staff.IsResponsibleTeacherAsync(command.ActorId, command.OfferingId, cancellationToken))
        {
            return StaffResult<StaffMemberDto>.Failure(
                StaffErrorCode.AccessDenied, "Samo odgovorni nastavnik ovog izvođenja može dodavati saradnike.");
        }

        if (offering.IsArchived || offering.State == OfferingState.Completed)
        {
            return StaffResult<StaffMemberDto>.Failure(
                StaffErrorCode.BusinessRule, "Završeno ili arhivirano izvođenje ne prima izmene.");
        }

        var user = await _users.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null)
        {
            return StaffResult<StaffMemberDto>.Failure(StaffErrorCode.NotFound, "Korisnik ne postoji.");
        }

        if (!user.IsActive)
        {
            return StaffResult<StaffMemberDto>.Failure(
                StaffErrorCode.BusinessRule, "Korisnički nalog je deaktiviran.");
        }

        var existing = await _assignments.GetActiveAsync(command.OfferingId, command.UserId, cancellationToken);
        if (existing is not null)
        {
            return StaffResult<StaffMemberDto>.Failure(
                StaffErrorCode.BusinessRule,
                $"Korisnik je već angažovan na ovom izvođenju kao {existing.Responsibility}.");
        }

        bool roleMatches =
            (command.Responsibility == Responsibility.Teacher && user.Role == UserRole.Teacher) ||
            (command.Responsibility == Responsibility.Assistant && user.Role == UserRole.Assistant);

        if (!roleMatches)
        {
            return StaffResult<StaffMemberDto>.Failure(
                StaffErrorCode.BusinessRule, "Uloga naloga ne odgovara traženoj odgovornosti.");
        }

        var assignment = new TeachingAssignment(
            Guid.NewGuid(), command.OfferingId, command.UserId, command.Responsibility);

        // Atomično: dva istovremena zahteva ne mogu oba da upišu isto angažovanje.
        if (!await _assignments.TryAddAsync(assignment, cancellationToken))
        {
            return StaffResult<StaffMemberDto>.Failure(
                StaffErrorCode.BusinessRule, "Korisnik je već angažovan na ovom izvođenju.");
        }

        return StaffResult<StaffMemberDto>.Success(
            new StaffMemberDto(user.Id, user.Username, user.FirstName, user.LastName, assignment.Responsibility));
    }
}

using Application.Academic;
using Application.Access;
using Domain.Academic;
using Domain.Common;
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

    public async Task<Result<StaffMemberDto>> HandleAsync(
        AddCollaboratorCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command is null)
        {
            return Result<StaffMemberDto>.Failure("Zahtev nije zadat.");
        }

        if (command.ActorId == Guid.Empty || command.OfferingId == Guid.Empty || command.UserId == Guid.Empty)
        {
            return Result<StaffMemberDto>.Failure("Izvršilac, izvođenje i korisnik moraju biti zadati.");
        }

        if (command.Responsibility == Responsibility.ResponsibleTeacher)
        {
            return Result<StaffMemberDto>.Failure("Odgovornog nastavnika dodeljuje administrator.");
        }

        var offering = await _offerings.GetByIdAsync(command.OfferingId, cancellationToken);
        if (offering is null)
        {
            return Result<StaffMemberDto>.Failure("Izvođenje ne postoji.");
        }

        // Ovlašćenje se proverava nad konkretnim izvođenjem, ne samo po ulozi.
        if (!await _staff.IsResponsibleTeacherAsync(command.ActorId, command.OfferingId, cancellationToken))
        {
            return Result<StaffMemberDto>.Failure(
                "Samo odgovorni nastavnik ovog izvođenja može dodavati saradnike.");
        }

        if (offering.IsArchived || offering.State == OfferingState.Completed)
        {
            return Result<StaffMemberDto>.Failure("Završeno ili arhivirano izvođenje ne prima izmene.");
        }

        var user = await _users.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null)
        {
            return Result<StaffMemberDto>.Failure("Korisnik ne postoji.");
        }

        if (!user.IsActive)
        {
            return Result<StaffMemberDto>.Failure("Korisnički nalog je deaktiviran.");
        }

        var existing = await _assignments.GetActiveAsync(command.OfferingId, command.UserId, cancellationToken);
        if (existing is not null)
        {
            return Result<StaffMemberDto>.Failure(
                $"Korisnik je već angažovan na ovom izvođenju kao {Name(existing.Responsibility)}.");
        }

        bool roleMatches =
            (command.Responsibility == Responsibility.Teacher && user.Role == UserRole.Teacher) ||
            (command.Responsibility == Responsibility.Assistant && user.Role == UserRole.Assistant);

        if (!roleMatches)
        {
            return Result<StaffMemberDto>.Failure("Uloga naloga ne odgovara traženoj odgovornosti.");
        }

        var assignment = new TeachingAssignment(
            Guid.NewGuid(), command.OfferingId, command.UserId, command.Responsibility);

        // Atomično: dva istovremena zahteva ne mogu oba da upišu isto angažovanje.
        if (!await _assignments.TryAddAsync(assignment, cancellationToken))
        {
            return Result<StaffMemberDto>.Failure("Korisnik je već angažovan na ovom izvođenju.");
        }

        return Result<StaffMemberDto>.Success(
            new StaffMemberDto(user.Id, user.Username, user.FirstName, user.LastName, assignment.Responsibility));
    }

    private static string Name(Responsibility responsibility) => responsibility switch
    {
        Responsibility.ResponsibleTeacher => "odgovorni nastavnik",
        Responsibility.Teacher => "nastavnik",
        Responsibility.Assistant => "asistent",
        _ => responsibility.ToString()
    };
}

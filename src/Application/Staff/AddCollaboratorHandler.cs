using Application.Academic;
using Application.Access;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;

namespace Application.Staff;

/// <summary>ST-005 (saradnici): odgovorni nastavnik dodaje nastavnika ili asistenta.</summary>
public sealed class AddCollaboratorHandler
{
    // čitač stanja izvođenja: postoji li, u kom je stanju i da li je arhivirano
    private readonly IOfferingStatusReader _offerings;
    private readonly ITeachingAssignmentRepository _assignments;
    private readonly IUserDirectory _users;
    private readonly ITeachingStaffQueries _staff;

    public AddCollaboratorHandler(
        IOfferingStatusReader offerings,
        ITeachingAssignmentRepository assignments,
        IUserDirectory users,
        ITeachingStaffQueries staff)
    {
        _offerings = offerings;
        _assignments = assignments;
        _users = users;
        _staff = staff;
    }

    // dodaje saradnika na izvođenje ako su sva pravila ispunjena, a ako nisu vraća grešku sa porukom
    public async Task<Result<StaffMemberDto>> HandleAsync(
        AddCollaboratorCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.ActorId == Guid.Empty || command.OfferingId == Guid.Empty || command.UserId == Guid.Empty)
        {
            return Result<StaffMemberDto>.Failure("Izvršilac, izvođenje i korisnik moraju biti zadati.");
        }

        // ulogu odgovornog nastavnika ne daje ovaj tok, nju dodeljuje administrator
        if (command.Responsibility == Responsibility.ResponsibleTeacher)
        {
            return Result<StaffMemberDto>.Failure(
            ResponsibleTeacherMessages.Explain(ResponsibleTeacherErrorCodes.NotAdministrator));
        }

        // izvođenje tražim kroz listu, prazna lista znači da ga nema
        var statuses = await _offerings.ListStatusesAsync(new[] { command.OfferingId }, cancellationToken);
        if (statuses.Count == 0)
        {
            return Result<StaffMemberDto>.Failure("Izvođenje ne postoji.");
        }

        var offering = statuses[0];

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

        // nalog tražim kroz listu, prazna lista znači da ne postoji
        var users = await _users.ListByIdAsync(command.UserId, cancellationToken);
        if (users.Count == 0)
        {
            return Result<StaffMemberDto>.Failure("Korisnik ne postoji.");
        }

        var user = users[0];

        if (!user.IsActive)
        {
            return Result<StaffMemberDto>.Failure("Korisnički nalog je deaktiviran.");
        }

        // ako korisnik već ima aktivno angažovanje, odbijam i navodim njegovu trenutnu ulogu
        var active = await _assignments.ListActiveByOfferingAsync(command.OfferingId, cancellationToken);
        var existing = active.Where(a => a.UserId == command.UserId).ToArray();
        if (existing.Length > 0)
        {
            return Result<StaffMemberDto>.Failure(
                $"Korisnik je već angažovan na ovom izvođenju kao {Name(existing[0].Responsibility)}.");
        }

        // tražena uloga mora da odgovara ulozi naloga (nastavnik za nastavnika, asistent za asistenta)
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

        // vraćam podatke o saradniku bez lozinke ili heša
        return Result<StaffMemberDto>.Success(
            new StaffMemberDto(user.Id, user.Username, user.FirstName, user.LastName, assignment.Responsibility));
    }

    // pretvara ulogu u tekst za poruku greške
    private static string Name(Responsibility responsibility) => responsibility switch
    {
        Responsibility.ResponsibleTeacher => "odgovorni nastavnik",
        Responsibility.Teacher => "nastavnik",
        Responsibility.Assistant => "asistent",
        _ => responsibility.ToString()
    };
}

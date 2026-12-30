using Application.Academic;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;

namespace Application.Staff;

/// <summary>
/// ST-005 (saradnici): odgovorni nastavnik uklanja nastavnika ili asistenta (soft delete),
/// a odgovornog nastavnika uklanja samo administrator.
/// </summary>
public sealed class RemoveCollaboratorHandler
{
    private readonly IOfferingStatusReader _offerings;
    private readonly ITeachingAssignmentRepository _assignments;
    private readonly ITeachingStaffQueries _staff;

    // izvor vremena, da mogu da upišem kada je saradnik uklonjen
    private readonly TimeProvider _time;

    public RemoveCollaboratorHandler(
        IOfferingStatusReader offerings,
        ITeachingAssignmentRepository assignments,
        ITeachingStaffQueries staff,
        TimeProvider time)
    {
        _offerings = offerings;
        _assignments = assignments;
        _staff = staff;
        _time = time;
    }

    // uklanja angažovanje sa izvođenja: red se ne briše, nego se upiše ko i kada ga je uklonio
    public async Task<Result> HandleAsync(
        RemoveCollaboratorCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.ActorId == Guid.Empty || command.OfferingId == Guid.Empty || command.UserId == Guid.Empty)
        {
            return Result.Failure("Izvršilac, izvođenje i korisnik moraju biti zadati.");
        }

        // izvođenje tražim kroz listu, prazna lista znači da ga nema
        var statuses = await _offerings.ListStatusesAsync(new[] { command.OfferingId }, cancellationToken);
        if (statuses.Count == 0)
        {
            return Result.Failure("Izvođenje ne postoji.");
        }

        var offering = statuses[0];

        // ko traži uklanjanje: odgovorni nastavnik ovog izvođenja ili administrator
        bool actorIsResponsible =
            await _staff.IsResponsibleTeacherAsync(command.ActorId, command.OfferingId, cancellationToken);
        bool actorIsAdministrator = await _staff.IsAdministratorAsync(command.ActorId, cancellationToken);

        if (!actorIsResponsible && !actorIsAdministrator)
        {
            return Result.Failure("Samo odgovorni nastavnik ovog izvođenja može uklanjati saradnike.");
        }

        if (offering.IsArchived || offering.State == OfferingState.Completed)
        {
            return Result.Failure("Završeno ili arhivirano izvođenje ne prima izmene.");
        }

        // angažovanje tražim kroz listu aktivnih, prazan niz znači da taj korisnik nije angažovan
        var active = await _assignments.ListActiveByOfferingAsync(command.OfferingId, cancellationToken);
        var matches = active.Where(a => a.UserId == command.UserId).ToArray();
        if (matches.Length == 0)
        {
            return Result.Failure("Saradnik nije angažovan na ovom izvođenju.");
        }

        var assignment = matches[0];

        if (assignment.Responsibility == Responsibility.ResponsibleTeacher)
        {
            // pravilo tima: poslednji odgovorni se ne uklanja, a ko traži uklanjanje sebe dobija poseban tekst
            var rule = ResponsibleTeacherRules.CheckRemoval(
                active,
                assignment,
                offering.State == OfferingState.Active,
                command.ActorId);
            if (rule.IsFailure)
            {
                return Result.Failure(ResponsibleTeacherMessages.Explain(rule.Error));
            }

            // odgovornog nastavnika uklanja samo administrator
            if (!actorIsAdministrator)
            {
                return Result.Failure(ResponsibleTeacherMessages.Explain(ResponsibleTeacherErrorCodes.OnlyAdministratorRemoves));
            }
        }
        else if (!actorIsResponsible)
        {
            // nastavnike i asistente uklanja samo odgovorni nastavnik izvođenja
            return Result.Failure("Samo odgovorni nastavnik ovog izvođenja može uklanjati saradnike.");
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

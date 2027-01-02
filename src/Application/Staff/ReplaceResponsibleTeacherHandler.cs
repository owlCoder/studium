using Application.Academic;
using Application.Access;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;

namespace Application.Staff;

/// <summary>ST-005 (odgovorni nastavnik): administrator mijenja odgovornog nastavnika drugim nastavnikom.</summary>
public sealed class ReplaceResponsibleTeacherHandler
{
    private readonly IOfferingStatusReader _offerings;
    private readonly ITeachingAssignmentRepository _assignments;
    private readonly IUserDirectory _users;
    private readonly TimeProvider _time;
    private readonly TeachingAssignmentService _service = new();

    public ReplaceResponsibleTeacherHandler(
        IOfferingStatusReader offerings,
        ITeachingAssignmentRepository assignments,
        IUserDirectory users,
        TimeProvider time)
    {
        _offerings = offerings;
        _assignments = assignments;
        _users = users;
        _time = time;
    }

    public async Task<Result> HandleAsync(
        ReplaceResponsibleTeacherCommand command,
        CancellationToken cancellationToken = default)
    {
        // 1. Ko traži: samo prijavljen administrator.
        if (!command.RequestedBy.IsValid || command.RequestedBy.Role != UserRole.Administrator)
            return Fail(ResponsibleTeacherErrorCodes.NotAdministrator);

        // 2. Izvođenje mora postojati i još primati izmjene. Prazna lista znači da ne postoji.
        var offerings = await _offerings.ListStatusesAsync(new[] { command.OfferingId }, cancellationToken);
        if (offerings.Count == 0)
            return Fail(ResponsibleTeacherErrorCodes.OfferingNotFound);

        var offering = offerings[0];
        if (offering.IsArchived || offering.State == OfferingState.Completed)
            return Fail(ResponsibleTeacherErrorCodes.OfferingClosed);

        // 3. Osoba koju mijenjamo mora trenutno biti odgovorni nastavnik na ovom izvođenju.
        var active = await _assignments.ListActiveByOfferingAsync(command.OfferingId, cancellationToken);
        var current = active
            .Where(a => a.UserId == command.CurrentUserId && a.Responsibility == Responsibility.ResponsibleTeacher)
            .ToList();
        if (current.Count == 0)
            return Fail(ResponsibleTeacherErrorCodes.CurrentResponsibleNotFound);

        // 4. Novi korisnik mora postojati, biti aktivan i imati ulogu nastavnika.
        var newUsers = await _users.ListByIdAsync(command.NewUserId, cancellationToken);
        if (newUsers.Count == 0)
            return Fail(ResponsibleTeacherErrorCodes.UserNotFound);

        var newUser = newUsers[0];
        if (!newUser.IsActive)
            return Fail(ResponsibleTeacherErrorCodes.UserInactive);

        if (newUser.Role != UserRole.Teacher)
            return Fail(ResponsibleTeacherErrorCodes.UserNotTeacher);

        // 5. Ko je već na izvođenju, unapređuje se; ko nije, dodaje se kao odgovorni.
        var existing = active.Where(a => a.UserId == command.NewUserId).ToList();
        if (existing.Any(a => a.Responsibility == Responsibility.ResponsibleTeacher))
            return Fail(ResponsibleTeacherErrorCodes.AlreadyResponsible);

        var newResponsible = existing.Count == 0
            ? Result<TeachingAssignment>.Success(new TeachingAssignment(
                Guid.NewGuid(), command.OfferingId, command.NewUserId, Responsibility.ResponsibleTeacher))
            : _service.PromoteToResponsible(existing[0]);
        if (newResponsible.IsFailure || newResponsible.Value is not TeachingAssignment promoted)
            return Fail(newResponsible.Error);

        // 6. Stari zapis se ne briše, nego se pamti ko ga je i kada uklonio.
        var removal = _service.Remove(current[0], command.RequestedBy.UserId, _time.GetUtcNow());
        if (removal.IsFailure || removal.Value is not TeachingAssignment removed)
            return Fail(removal.Error);

        // 7. Uklanjanje i upis idu zajedno. False znači da je neko u međuvremenu promijenio osoblje.
        return await _assignments.ReplaceAsync(removed, promoted, cancellationToken)
            ? Result.Success()
            : Fail(ResponsibleTeacherErrorCodes.CurrentResponsibleNotFound);
    }

    // Korisnik dobija objašnjenje, a ne tehnički kod.
    private static Result Fail(string errorCode) =>
        Result.Failure(ResponsibleTeacherMessages.Explain(errorCode));
}

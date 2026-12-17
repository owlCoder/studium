using Application.Academic;
using Application.Access;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;

namespace Application.Staff;

/// <summary>ST-005 (odgovorni nastavnik): administrator mijenja odgovornog nastavnika drugim nastavnikom.</summary>
public sealed class ReplaceResponsibleTeacherHandler
{
    private readonly ICourseOfferingRepository _offerings;
    private readonly ITeachingAssignmentRepository _assignments;
    private readonly IUserDirectory _users;
    private readonly TimeProvider _time;
    private readonly TeachingAssignmentService _service = new();

    public ReplaceResponsibleTeacherHandler(
        ICourseOfferingRepository offerings,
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
        if (command?.RequestedBy is not { IsValid: true, Role: UserRole.Administrator })
            return Fail(ResponsibleTeacherErrorCodes.NotAdministrator);

        // 2. Izvođenje mora postojati i još primati izmjene.
        var offering = await _offerings.GetByIdAsync(command.OfferingId, cancellationToken);
        if (offering is null)
            return Fail(ResponsibleTeacherErrorCodes.OfferingNotFound);

        if (offering.IsArchived || offering.State == OfferingState.Completed)
            return Fail(ResponsibleTeacherErrorCodes.OfferingClosed);

        // 3. Osoba koju mijenjamo mora trenutno biti odgovorni nastavnik na ovom izvođenju.
        var active = await _assignments.ListActiveByOfferingAsync(command.OfferingId, cancellationToken);
        var current = active.FirstOrDefault(a =>
            a.UserId == command.CurrentUserId && a.Responsibility == Responsibility.ResponsibleTeacher);
        if (current is null)
            return Fail(ResponsibleTeacherErrorCodes.CurrentResponsibleNotFound);

        // 4. Novi korisnik mora postojati, biti aktivan i imati ulogu nastavnika.
        var newUser = await _users.GetByIdAsync(command.NewUserId, cancellationToken);
        if (newUser is null)
            return Fail(ResponsibleTeacherErrorCodes.UserNotFound);

        if (!newUser.IsActive)
            return Fail(ResponsibleTeacherErrorCodes.UserInactive);

        if (newUser.Role != UserRole.Teacher)
            return Fail(ResponsibleTeacherErrorCodes.UserNotTeacher);

        // 5. Ko je već na izvođenju, unapređuje se; ko nije, dodaje se kao odgovorni.
        var existing = active.FirstOrDefault(a => a.UserId == command.NewUserId);
        if (existing is not null && existing.Responsibility == Responsibility.ResponsibleTeacher)
            return Fail(ResponsibleTeacherErrorCodes.AlreadyResponsible);

        var newResponsible = existing is null
            ? Result<TeachingAssignment>.Success(new TeachingAssignment(
                Guid.NewGuid(), command.OfferingId, command.NewUserId, Responsibility.ResponsibleTeacher))
            : _service.PromoteToResponsible(existing);
        if (newResponsible.IsFailure || newResponsible.Value is null)
            return Fail(newResponsible.Error);

        // 6. Stari zapis se ne briše, nego se pamti ko ga je i kada uklonio.
        var removal = _service.Remove(current, command.RequestedBy.UserId, _time.GetUtcNow());
        if (removal.IsFailure || removal.Value is null)
            return Fail(removal.Error);

        // 7. Uklanjanje i upis idu zajedno. False znači da je neko u međuvremenu promijenio osoblje.
        return await _assignments.ReplaceAsync(removal.Value, newResponsible.Value, cancellationToken)
            ? Result.Success()
            : Fail(ResponsibleTeacherErrorCodes.CurrentResponsibleNotFound);
    }

    // Korisnik dobija objašnjenje, a ne tehnički kod.
    private static Result Fail(string errorCode) =>
        Result.Failure(ResponsibleTeacherMessages.Explain(errorCode));
}

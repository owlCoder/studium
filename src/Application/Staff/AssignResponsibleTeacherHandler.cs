using Application.Academic;
using Application.Access;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;

namespace Application.Staff;

/// <summary>ST-005 (odgovorni nastavnik): administrator dodjeljuje odgovornog nastavnika izvođenju.</summary>
public sealed class AssignResponsibleTeacherHandler
{
    private readonly ICourseOfferingRepository _offerings;
    private readonly ITeachingAssignmentRepository _assignments;
    private readonly IUserDirectory _users;

    public AssignResponsibleTeacherHandler(
        ICourseOfferingRepository offerings,
        ITeachingAssignmentRepository assignments,
        IUserDirectory users)
    {
        _offerings = offerings;
        _assignments = assignments;
        _users = users;
    }

    public async Task<Result> HandleAsync(
        AssignResponsibleTeacherCommand command,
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

        // 3. Korisnik mora postojati, biti aktivan i imati ulogu nastavnika.
        var user = await _users.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null)
            return Fail(ResponsibleTeacherErrorCodes.UserNotFound);

        if (!user.IsActive)
            return Fail(ResponsibleTeacherErrorCodes.UserInactive);

        if (user.Role != UserRole.Teacher)
            return Fail(ResponsibleTeacherErrorCodes.UserNotTeacher);

        // 4. Poslovno pravilo: ista osoba nema dva aktivna angažovanja na istom izvođenju.
        var active = await _assignments.ListActiveByOfferingAsync(command.OfferingId, cancellationToken);
        var check = ResponsibleTeacherRules.CheckAssignment(active, command.OfferingId, command.UserId);
        if (check.IsFailure)
            return Fail(check.Error);

        // 5. Upis. TryAddAsync vraća false ako je neko u međuvremenu već dodao istu osobu.
        var assignment = new TeachingAssignment(
            Guid.NewGuid(), command.OfferingId, command.UserId, Responsibility.ResponsibleTeacher);

        return await _assignments.TryAddAsync(assignment, cancellationToken)
            ? Result.Success()
            : Fail(ResponsibleTeacherErrorCodes.AlreadyAssigned);
    }

    // Korisnik dobija objašnjenje, a ne tehnički kod.
    private static Result Fail(string errorCode) =>
        Result.Failure(ResponsibleTeacherMessages.Explain(errorCode));
}

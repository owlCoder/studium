using Domain.Common;

namespace Domain.Staff;

/// <summary>
/// ST-005 (odgovorni nastavnik): poslovna pravila nad angažovanjima jednog izvođenja.
/// Čiste funkcije bez pristupa bazi; angažovanja i stanje izvođenja (ST-004) dobijaju se spolja.
/// Računaju se samo aktivna angažovanja (<see cref="TeachingAssignment.IsActive"/>), jer uklonjeni zapisi ostaju.
/// Greške se vraćaju kao <see cref="Result"/> sa kodom iz <see cref="ResponsibleTeacherErrorCodes"/>, bez izuzetaka.
/// </summary>
public static class ResponsibleTeacherRules
{
    /// <summary>
    /// Ista osoba ne može imati dva aktivna angažovanja na istom izvođenju
    /// (projektna odluka tima; nije eksplicitno u specifikaciji).
    /// </summary>
    public static Result CheckAssignment(
        IEnumerable<TeachingAssignment>? offeringAssignments,
        Guid offeringId,
        Guid userId)
    {
        if (offeringAssignments is null)
            return Result.Failure(ResponsibleTeacherErrorCodes.AssignmentsRequired);

        bool alreadyAssigned = offeringAssignments.Any(a =>
            a.IsActive && a.OfferingId == offeringId && a.UserId == userId);

        return alreadyAssigned
            ? Result.Failure(ResponsibleTeacherErrorCodes.AlreadyAssigned)
            : Result.Success();
    }

    /// <summary>
    /// Aktivno izvođenje mora imati najmanje jednog odgovornog nastavnika. Zato se uklanjanje poslednjeg
    /// aktivnog odgovornog odbija, što pokriva i slučaj kada odgovorni pokuša da ukloni sebe
    /// dok nije određen drugi.
    /// </summary>
    public static Result CheckRemoval(
        IEnumerable<TeachingAssignment>? offeringAssignments,
        TeachingAssignment? toRemove,
        bool offeringIsActive)
    {
        if (offeringAssignments is null)
            return Result.Failure(ResponsibleTeacherErrorCodes.AssignmentsRequired);
        if (toRemove is null)
            return Result.Failure(ResponsibleTeacherErrorCodes.AssignmentRequired);
        if (!toRemove.IsActive)
            return Result.Failure(ResponsibleTeacherErrorCodes.AssignmentNotActive);

        if (!offeringIsActive || toRemove.Responsibility != Responsibility.ResponsibleTeacher)
            return Result.Success();

        bool anotherResponsible = offeringAssignments.Any(a =>
            a.IsActive
            && a.OfferingId == toRemove.OfferingId
            && a.Responsibility == Responsibility.ResponsibleTeacher
            && a.Id != toRemove.Id);

        return anotherResponsible
            ? Result.Success()
            : Result.Failure(ResponsibleTeacherErrorCodes.LastResponsibleTeacher);
    }
}

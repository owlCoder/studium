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

    /// <summary>
    /// Isto pravilo kao CheckRemoval bez četvrtog parametra,
    /// ali zna ko traži uklanjanje. Kada odgovorni nastavnik pokušava da ukloni sebe, a jedini je odgovorni,
    /// vraća poseban kod <see cref="ResponsibleTeacherErrorCodes.CannotRemoveSelf"/>, da bi dobio objašnjenje
    /// upućeno njemu (šta treba da uradi), a ne opšte objašnjenje za administratora.
    /// </summary>
    public static Result CheckRemoval(
        IEnumerable<TeachingAssignment>? offeringAssignments,
        TeachingAssignment? toRemove,
        bool offeringIsActive,
        Guid requestedBy)
    {
        var result = CheckRemoval(offeringAssignments, toRemove, offeringIsActive);

        bool removingSelf = toRemove is not null && toRemove.UserId == requestedBy;
        return result.IsFailure && removingSelf && result.Error == ResponsibleTeacherErrorCodes.LastResponsibleTeacher
            ? Result.Failure(ResponsibleTeacherErrorCodes.CannotRemoveSelf)
            : result;
    }
}

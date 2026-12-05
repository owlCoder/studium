namespace Domain.Enrollments;

/// <summary>
/// Poruke o odbijanju za članstvo studenta na izvođenju (ST-006).
/// Vraćaju se kroz <see cref="Domain.Common.Result"/> umesto izuzetaka (ADR-0006).
/// </summary>
public static class EnrollmentErrors
{
    public const string MissingId = "Identifikator članstva mora biti zadat.";
    public const string MissingStudent = "Identifikator studenta mora biti zadat.";
    public const string MissingCourseOffering = "Identifikator izvođenja predmeta mora biti zadat.";
    public const string AlreadyEnded = "Članstvo je već prekinuto.";
    public const string MissingEnrollment = "Članstvo nije zadato.";
    public const string NoActiveEnrollment =
        "Student nema aktivno članstvo na ovom izvođenju predmeta – predaja rada nije dozvoljena.";
}

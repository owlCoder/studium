
namespace Application.Courses;

/// <summary>
/// Šifre grešaka koje mogu nastati tokom izmene kataloškog predmeta.
/// </summary>
public static class UpdateCourseErrorCodes
{
    /// <summary>
    /// Predmet sa zadatim identifikatorom ne postoji.
    /// </summary>
    public const string CourseNotFound = "CourseNotFound";

    /// <summary>
    /// Drugi predmet već koristi zadatu oznaku.
    /// </summary>
    public const string DuplicateCourseCode = "DuplicateCourseCode";

    /// <summary>
    /// Promena oznake nije dozvoljena zbog postojećih aktivnih izvođenja.
    /// </summary>
    public const string CourseCodeLocked = "CourseCodeLocked";

    /// <summary>
    /// Dostavljeni podaci predmeta nisu ispravni.
    /// </summary>
    public const string InvalidCourseData = "InvalidCourseData";

    /// <summary>
    /// Memorijsko skladište ili drugi izvor podataka nije dostupan.
    /// </summary>
    public const string CoursesUnavailable = "CoursesUnavailable";

    /// <summary>
    /// Zahtev za izmenu je otkazan.
    /// </summary>
    public const string RequestCancelled = "RequestCancelled";
}

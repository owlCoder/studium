namespace Application.Courses;

/// <summary>
/// Greške koje mogu nastati prilikom izmene predmeta.
/// </summary>
public static class UpdateCourseErrorCodes
{
    public const string CourseNotFound = "CourseNotFound";

    public const string DuplicateCourseCode = "DuplicateCourseCode";

    public const string CourseCodeLocked = "CourseCodeLocked";

    public const string InvalidCourseData = "InvalidCourseData";

    public const string CoursesUnavailable = "CoursesUnavailable";

    public const string RequestCancelled = "RequestCancelled";
}

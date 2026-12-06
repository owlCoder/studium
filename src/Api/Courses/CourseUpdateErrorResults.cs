
using Application.Courses;

namespace Api.Courses;

/// <summary>
/// Prevodi greške izmene predmeta u odgovarajuće HTTP odgovore.
/// Koristi se isključivo za PUT operaciju izmene predmeta.
/// </summary>
public static class CourseUpdateErrorResults
{
    public static IResult From(string errorCode) => errorCode switch
    {
        UpdateCourseErrorCodes.CourseNotFound =>
            Results.NotFound(Body("Predmet ne postoji.", errorCode)),

        UpdateCourseErrorCodes.DuplicateCourseCode =>
            Results.Conflict(Body("Predmet sa ovom oznakom već postoji.", errorCode)),

        UpdateCourseErrorCodes.CourseCodeLocked =>
            Results.Conflict(Body("Oznaka predmeta se ne može menjati dok postoje aktivna izvođenja.", errorCode)),

        UpdateCourseErrorCodes.InvalidCourseData =>
            Results.BadRequest(Body("Podaci o predmetu nisu ispravni.", errorCode)),

        UpdateCourseErrorCodes.CoursesUnavailable =>
            Results.Json(
                Body("Katalog predmeta trenutno nije dostupan.", errorCode),
                statusCode: StatusCodes.Status500InternalServerError),

        // Zadržava se postojeća projektna konvencija za RequestCancelled.
        UpdateCourseErrorCodes.RequestCancelled =>
            Results.StatusCode(499),

        _ =>
            Results.Json(
                Body("Izmena predmeta trenutno nije dostupna.", errorCode),
                statusCode: StatusCodes.Status500InternalServerError)
    };

    private static object Body(string message, string code) => new { error = message, code };
}


using Application.Courses;

namespace Api.Courses;

/// <summary>
/// Jedino mesto gde se šifra odbijanja iz ST-003 prevodi u HTTP odgovor.
/// Poslovna pravila su u handlerima, a ovde je samo prevod.
/// </summary>
public static class CourseErrorResults
{
    public static IResult From(string errorCode) => errorCode switch
    {
        CourseErrorCodes.CourseNotFound =>
            Results.NotFound(Body("Predmet ne postoji.", errorCode)),

        CourseErrorCodes.QueryTooLong =>
            Results.BadRequest(Body("Upit je predugačak.", errorCode)),

        CourseErrorCodes.RequestCancelled =>
            Results.StatusCode(499),

        _ =>
            Results.Json(
                Body("Katalog predmeta trenutno nije dostupan.", errorCode),
                statusCode: StatusCodes.Status500InternalServerError)
    };

    private static object Body(string message, string code) => new { error = message, code };
}

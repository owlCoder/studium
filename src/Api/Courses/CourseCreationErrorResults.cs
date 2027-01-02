using Application.Courses;

namespace Api.Courses;

public static class CourseCreationErrorResults
{
    public static IResult From(string errorCode)
    {
        return errorCode switch
        {
            CreateCourseErrorCodes.InvalidCourseData =>
                Results.BadRequest(
                    Body(
                        "Podaci o predmetu nisu ispravni.",
                        errorCode)),

            CreateCourseErrorCodes.DuplicateCourseCode =>
                Results.Conflict(
                    Body(
                        "Predmet sa navedenom oznakom već postoji.",
                        errorCode)),

            CreateCourseErrorCodes.DuplicateCourseId =>
                Results.Conflict(
                    Body(
                        "Predmet sa navedenim identifikatorom već postoji.",
                        errorCode)),

            CreateCourseErrorCodes.RequestCancelled =>
                Results.StatusCode(499),

            CreateCourseErrorCodes.CourseStorageInvalid =>
                Results.Json(
                    Body(
                        "Skladište predmeta sadrži neispravne podatke.",
                        errorCode),
                    statusCode: StatusCodes.Status500InternalServerError),

            CreateCourseErrorCodes.CourseStorageUnavailable =>
                Results.Json(
                    Body(
                        "Skladište predmeta trenutno nije dostupno.",
                        errorCode),
                    statusCode: StatusCodes.Status503ServiceUnavailable),

            _ =>
                Results.Json(
                    Body(
                        "Došlo je do greške prilikom kreiranja predmeta.",
                        errorCode),
                    statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    private static object Body(string message, string code)
    {
        return new
        {
            error = message,
            code
        };
    }
}

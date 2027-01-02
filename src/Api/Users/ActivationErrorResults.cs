using Domain.Users;

namespace Api.Users;

public static class ActivationErrorResults
{
    public static IResult From(string errorCode) => errorCode switch
    {
        ActivationErrorCodes.NotAuthenticated => Results.Unauthorized(),
        ActivationErrorCodes.NotAuthorized => Results.Json(
            Body("Samo administrator može da izda kod.", errorCode),
            statusCode: StatusCodes.Status403Forbidden),
        ActivationErrorCodes.CodeRequired => Results.BadRequest(Body("Kod je obavezan.", errorCode)),
        ActivationErrorCodes.UserNotFound => Results.NotFound(Body("Korisnik ne postoji.", errorCode)),
        ActivationErrorCodes.CodeNotFound => Results.NotFound(Body("Kod nije pronađen.", errorCode)),
        ActivationErrorCodes.AlreadyActivated => Results.Conflict(Body("Nalog je već aktiviran.", errorCode)),
        ActivationErrorCodes.CodeExpired => Results.Conflict(Body("Kod je istekao.", errorCode)),
        ActivationErrorCodes.CodeAlreadyUsed => Results.Conflict(Body("Kod je već iskorišćen.", errorCode)),
        _ => Results.Json(
            Body("Aktivacija trenutno nije dostupna.", errorCode),
            statusCode: StatusCodes.Status500InternalServerError)
    };

    private static object Body(string message, string code) => new { error = message, code };
}

using Domain.Entities;
using Domain.Results;
using Microsoft.AspNetCore.Http;

namespace Api;

/// <summary>
/// Preslikava greške pravila grupa (<see cref="GroupErrors"/>) u HTTP odgovor:
/// neispravan zahtev 400, zabranjeno 403, nije pronađeno 404, konflikt 409.
/// Zajedničko za kontrolere i minimalne rute, da statusi ostanu isti svuda.
/// </summary>
internal static class GroupHttp
{
    public static int StatusOf(Error error) => error.Code switch
    {
        GroupErrors.NotFoundCode => StatusCodes.Status404NotFound,
        GroupErrors.ForbiddenCode => StatusCodes.Status403Forbidden,
        GroupErrors.ConflictCode => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status400BadRequest
    };

    /// <summary>Odgovor za minimalne rute (Program.cs, Sprint2Registration.*).</summary>
    public static IResult ToHttpResult(Error error) => error.Code switch
    {
        GroupErrors.NotFoundCode => Results.NotFound(error.Message),
        GroupErrors.ForbiddenCode => Results.StatusCode(StatusCodes.Status403Forbidden),
        GroupErrors.ConflictCode => Results.Conflict(error.Message),
        _ => Results.BadRequest(error.Message)
    };
}

using Domain.Results;

namespace Domain.Entities;

/// <summary>
/// Greške pravila grupa i ciljne publike. Umesto izuzetaka (ADR-0006) operacije vraćaju
/// <see cref="Result"/> sa ovim greškama; Api sloj po kodu bira HTTP status
/// (neispravan zahtev 400, zabranjeno 403, nije pronađeno 404, konflikt 409).
/// </summary>
public static class GroupErrors
{
    public const string InvalidCode = "grupe.neispravan_zahtev";
    public const string ForbiddenCode = "grupe.zabranjeno";
    public const string NotFoundCode = "grupe.nije_pronadjeno";
    public const string ConflictCode = "grupe.konflikt";

    public static Error Invalid(string message) => new(InvalidCode, message);

    public static Error Forbidden(string message) => new(ForbiddenCode, message);

    public static Error NotFound(string message) => new(NotFoundCode, message);

    public static Error Conflict(string message) => new(ConflictCode, message);
}

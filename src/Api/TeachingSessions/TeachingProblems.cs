namespace Api.TeachingSessions;

/// <summary>
/// Zajednički odgovori kada sistem odbije zahtev za termin ili prisustvo.
/// Poruka (polje <c>detail</c>) je ona iz domena ili slučaja upotrebe, na srpskom.
/// </summary>
/// <remarks>
/// 400: neispravni podaci u zahtevu (npr. završetak pre početka).
/// 404: termin ne postoji.
/// 409: zahtev je ispravan, ali ga stanje termina ne dozvoljava (npr. unos za otkazan termin).
/// 503: skladište ne može da sačuva ili učita podatke.
/// </remarks>
public static class TeachingProblems
{
    public static IResult Invalid(string message) =>
        Results.Problem(title: "Neispravan zahtev", detail: message, statusCode: StatusCodes.Status400BadRequest);

    /// <summary>
    /// Poruka bez dodatka „(Parameter '...')” koji .NET dodaje na kraj.
    /// </summary>
    public static IResult Invalid(ArgumentException exception) =>
        Invalid(exception.ParamName is null
            ? exception.Message
            : exception.Message.Replace($" (Parameter '{exception.ParamName}')", string.Empty));

    public static IResult Rejected(string message) =>
        Results.Problem(title: "Zahtev je odbijen", detail: message, statusCode: StatusCodes.Status409Conflict);

    public static IResult SessionNotFound() =>
        Results.Problem(title: "Termin ne postoji", detail: "Termin ne postoji.", statusCode: StatusCodes.Status404NotFound);

    /// <summary>503: skladište trenutno ne radi; zahtev nije sačuvan.</summary>
    public static IResult StorageUnavailable() =>
        Results.Problem(title: "Skladište nije dostupno", detail: StorageFailureFilter.Message,
            statusCode: StatusCodes.Status503ServiceUnavailable);
}

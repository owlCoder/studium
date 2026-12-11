using Domain.Results;

namespace Domain.Reviews.Services;

/// <summary>ST-014: pravila za stavku komentara pregleda.</summary>
public static class KomentarPregledaService
{
    /// <summary>Pravi stavku komentara; prazan tekst vraća <see cref="ReviewErrors.EmptyComment"/>.</summary>
    public static Result<KomentarPregleda> Kreiraj(string? tekst, int redniBroj) =>
        string.IsNullOrWhiteSpace(tekst)
            ? Result<KomentarPregleda>.Failure(ReviewErrors.EmptyComment)
            : Result<KomentarPregleda>.Success(new KomentarPregleda(tekst, redniBroj));
}

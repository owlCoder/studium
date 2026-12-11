using System;
using Domain.Results;

namespace Domain.Reviews.Services;

/// <summary>
/// ST-014: pravila nad <see cref="PregledRada"/>: izmena nacrta, stavke komentara i objava.
/// Kad pravilo nije ispunjeno, pregled ostaje nepromenjen i vraća se greška iz <see cref="ReviewErrors"/>.
/// </summary>
public static class PregledRadaService
{
    /// <summary>Menja nacrt; objavljen pregled vraća <see cref="ReviewErrors.AlreadyPublished"/>.</summary>
    public static Result AzurirajNacrt(PregledRada pregled, string komentar, string autorId, ReviewOutcome? outcome)
    {
        if (pregled is null)
            return Result.Failure(ReviewErrors.InvalidInput);

        if (pregled.State != ReviewState.Nacrt)
            return Result.Failure(ReviewErrors.AlreadyPublished);

        pregled.Komentar = komentar;
        pregled.AutorId = autorId;
        pregled.Outcome = outcome;
        return Result.Success();
    }

    /// <summary>Dodaje stavku komentara; prazan tekst vraća <see cref="ReviewErrors.EmptyComment"/>.</summary>
    public static Result DodajStavkuKomentara(PregledRada pregled, string? tekst, int redniBroj)
    {
        if (pregled is null)
            return Result.Failure(ReviewErrors.InvalidInput);

        var stavka = KomentarPregledaService.Kreiraj(tekst, redniBroj);
        if (!stavka.IsSuccess)
            return Result.Failure(stavka.Error);

        pregled.Stavke.Add(stavka.Value);
        return Result.Success();
    }

    /// <summary>
    /// Objavljuje pregled. Greške: <see cref="ReviewErrors.AlreadyPublished"/>,
    /// <see cref="ReviewErrors.NoviRokRequired"/> ili <see cref="ReviewErrors.NoviRokNotAllowed"/>.
    /// </summary>
    public static Result Objavi(PregledRada pregled, ReviewOutcome outcome, DateTime? noviRok = null)
    {
        if (pregled is null)
            return Result.Failure(ReviewErrors.InvalidInput);

        if (pregled.State == ReviewState.Objavljen)
            return Result.Failure(ReviewErrors.AlreadyPublished);

        if (outcome == ReviewOutcome.PotrebnaDorada && (!noviRok.HasValue || noviRok.Value <= DateTime.UtcNow))
            return Result.Failure(ReviewErrors.NoviRokRequired);

        // Novi rok postoji samo uz doradu: prihvaćen rad sa rokom bi studentu pokazao rok koji ne važi.
        if (outcome != ReviewOutcome.PotrebnaDorada && noviRok.HasValue)
            return Result.Failure(ReviewErrors.NoviRokNotAllowed);

        pregled.Outcome = outcome;
        pregled.NoviRok = noviRok;
        pregled.State = ReviewState.Objavljen;
        return Result.Success();
    }
}

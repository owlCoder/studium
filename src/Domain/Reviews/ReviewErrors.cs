using Domain.Results;

namespace Domain.Reviews;

/// <summary>
/// ST-014: sve greške pregleda rada na jednom mestu. Domen i handleri vraćaju ih kroz
/// <see cref="Result"/>, a endpoint ih prevodi u HTTP status (ReviewEndpoints.ToHttp).
/// </summary>
public static class ReviewErrors
{
    // --- Unos (400) ---

    public static readonly Error InvalidInput =
        new("Review.InvalidInput", "Neispravni podaci: predaja, autor i komentar su obavezni, a ishod mora biti poznat.");

    public static readonly Error EmptyComment =
        new("Review.EmptyComment", "Tekst komentara ne može biti prazan.");

    public static readonly Error NoviRokRequired =
        new("Review.NoviRokRequired", "Za ishod 'Potrebna dorada' mora biti definisan novi rok u budućnosti.");

    public static readonly Error NoviRokNotAllowed =
        new("Review.NoviRokNotAllowed", "Novi rok se zadaje samo za ishod 'Potrebna dorada'.");

    // --- Pristup i postojanje (403 / 404) ---

    public static readonly Error NotFound =
        new("Review.NotFound", "Predaja ili nacrt pregleda ne postoje.");

    public static readonly Error Forbidden =
        new("Review.Forbidden", "Nemate pravo nad pregledom ove predaje.");

    public static readonly Error NotPublished =
        new("Review.NotPublished", "Pregled rada još nije objavljen.");

    // --- Stanje (409) ---

    public static readonly Error AlreadyPublished =
        new("Review.AlreadyPublished", "Pregled je već objavljen i ne može se menjati.");

    public static readonly Error AlreadyExists =
        new("Review.AlreadyExists", "Pregled za ovu predaju već postoji.");

    // --- Dorada rada (verzije predaje) ---

    public static readonly Error MissingSubmissionVersion =
        new("Review.MissingSubmissionVersion", "Pregled mora biti vezan za ID konkretne verzije predaje.");

    public static readonly Error VersionNotFound =
        new("Review.VersionNotFound", "Verzija predaje na koju se pregled odnosi ne postoji.");

    public static readonly Error TaskNotPublished =
        new("Review.TaskNotPublished", "Zadatak nije objavljen, pa se dorada ne može odobriti ni predati.");

    public static readonly Error EmptyRevisionContent =
        new("Review.EmptyRevisionContent", "Sadržaj ispravljenog rada ne može biti prazan.");

    public static readonly Error NotRevisionOwner =
        new("Review.NotRevisionOwner", "Student može predati doradu isključivo za sopstveni rad.");

    public static readonly Error RevisionNotApproved =
        new("Review.RevisionNotApproved", "Dorada nije odobrena ili pregled još nije objavljen studentu.");

    public static readonly Error RevisionDeadlinePassed =
        new("Review.RevisionDeadlinePassed", "Novi rok za predaju dorade je istekao.");
}

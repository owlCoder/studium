using Domain.Results;

namespace Application.Submissions;

/// <summary>
/// ST-013: greške pregleda pristiglih radova koje nisu vezane za pravo pristupa.
/// Greške pristupa (neprijavljen korisnik, odbijen pristup) su u <see cref="SubmissionAccessPolicy"/>.
/// </summary>
public static class SubmissionReviewErrors
{
    public static readonly Error TaskNotFound =
        new("TaskNotFound", "Zadatak nije pronađen.");

    public static readonly Error SubmissionNotFound =
        new("SubmissionNotFound", "Predaja nije pronađena.");

    public static readonly Error InvalidCategory =
        new("InvalidCategory", "Nepoznata kategorija pregleda.");

    public static readonly Error UnknownReviewOutcome =
        new("UnknownReviewOutcome", "Nepoznat ishod pregleda.");
}

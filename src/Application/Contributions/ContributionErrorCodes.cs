namespace Application.Contributions;

/// <summary>
/// Kodovi grešaka pregleda doprinosa (ST-026). Kod je vrednost <c>Result.Error</c>; pozivalac
/// (Api, konzola) odlučuje na osnovu koda, a korisniku prikazuje poruku iz <see cref="MessageFor"/>.
/// Oblik koda je <c>oblast.razlog</c>, kao u referentnom projektu (Logger-Bloger) i ADR-0005.
/// </summary>
public static class ContributionErrorCodes
{
    /// <summary>Nema prijavljenog korisnika (prazan ID). Api: 401.</summary>
    public const string UserRequired = "doprinos.korisnik_obavezan";

    /// <summary>
    /// Doprinos ne postoji ILI pozivalac nema pravo nad njim. Namerno je ISTI kod i ista poruka za oba
    /// slučaja, da se ne otkriva da tuđi doprinos postoji. Api: 404.
    /// </summary>
    public const string NotAvailable = "doprinos.nije_dostupan";

    public static string MessageFor(string code) => code switch
    {
        UserRequired => "Za pregled doprinosa potrebna je prijava.",
        NotAvailable => "Doprinos ne postoji ili nemate pravo pristupa.",
        _ => "Pregled doprinosa nije uspeo."
    };
}

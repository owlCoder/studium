namespace Studium.Domain.ST015.Entities;

public sealed record RezultatProvereRoka(
    bool Prihvacena,
    bool Zakasnela,
    DateTime StvarnoVremePredaje,
    DateTime PrimenljiviRedovniRok,
    TimeSpan Kasnjenje,
    string RazlogOdbijanja)
{
    public static RezultatProvereRoka Blagovremena(DateTime stvarnoVremePredaje, DateTime primenljiviRedovniRok) =>
        new(
            Prihvacena: true,
            Zakasnela: false,
            StvarnoVremePredaje: stvarnoVremePredaje,
            PrimenljiviRedovniRok: primenljiviRedovniRok,
            Kasnjenje: TimeSpan.Zero,
            RazlogOdbijanja: string.Empty);

    public static RezultatProvereRoka PrihvacenaZakasnela(DateTime stvarnoVremePredaje, DateTime primenljiviRedovniRok) =>
        new(
            Prihvacena: true,
            Zakasnela: true,
            StvarnoVremePredaje: stvarnoVremePredaje,
            PrimenljiviRedovniRok: primenljiviRedovniRok,
            Kasnjenje: stvarnoVremePredaje - primenljiviRedovniRok,
            RazlogOdbijanja: string.Empty);

    public static RezultatProvereRoka Odbijena(
        DateTime stvarnoVremePredaje,
        DateTime primenljiviRedovniRok,
        string razlogOdbijanja) =>
        new(
            Prihvacena: false,
            Zakasnela: true,
            StvarnoVremePredaje: stvarnoVremePredaje,
            PrimenljiviRedovniRok: primenljiviRedovniRok,
            Kasnjenje: stvarnoVremePredaje - primenljiviRedovniRok,
            RazlogOdbijanja: razlogOdbijanja);
}
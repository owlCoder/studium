namespace Studium.Domain.ST015.Entities;

public sealed class Zadatak
{
    public Guid Id { get; private set; }
    public DateTime ZajednickiRok { get; private set; }
    public bool DozvoljenoKasnjenje { get; private set; }
    public DateTime? DodatniDatumZaKasnjenje { get; private set; }

    private Zadatak() { }
    public Zadatak(Guid id, DateTime zajednickiRok) => (Id, ZajednickiRok) = (id, zajednickiRok);

    public void PromeniZajednickiRok(DateTime noviZajednickiRok)
    {
        if(DozvoljenoKasnjenje && DodatniDatumZaKasnjenje.HasValue && DodatniDatumZaKasnjenje.Value <= noviZajednickiRok)
            throw new InvalidOperationException("Dodatni datum za zakasnele predaje mora biti kasniji od novog zajednickog roka.");

        ZajednickiRok = noviZajednickiRok;
    }

    public void DozvoliZakasnelePredaje(DateTime doDatuma)
    {
        if (doDatuma <= ZajednickiRok)
            throw new InvalidOperationException("Dodatni datum za zakasnele predaje mora biti kasniji od zajednickog roka.");

        DozvoljenoKasnjenje = true;
        DodatniDatumZaKasnjenje = doDatuma;
    }

    public void ZabraniZakasnelePredaje()
    {
        DozvoljenoKasnjenje = false;
        DodatniDatumZaKasnjenje = null;
    }

    public RezultatProvereRoka EvaluirajPredaju(
        DateTime stvarnoVremePredaje,
        StudentZadatakRok? studentRok = null,
        bool jeDorada = false)
    {
        var primenljiviRedovniRok = studentRok is not null
            ? studentRok.IzracunajPrimenljiviRok(ZajednickiRok, jeDorada)
            : ZajednickiRok;

        if (stvarnoVremePredaje <= primenljiviRedovniRok)
            return RezultatProvereRoka.Blagovremena(stvarnoVremePredaje, primenljiviRedovniRok);

        if (DozvoljenoKasnjenje && DodatniDatumZaKasnjenje.HasValue)
        {
            var krajnjaGranica = DodatniDatumZaKasnjenje.Value > primenljiviRedovniRok
                ? DodatniDatumZaKasnjenje.Value
                : primenljiviRedovniRok;

            if (stvarnoVremePredaje <= krajnjaGranica)
                return RezultatProvereRoka.PrihvacenaZakasnela(stvarnoVremePredaje, primenljiviRedovniRok);

            return RezultatProvereRoka.Odbijena(
                stvarnoVremePredaje,
                primenljiviRedovniRok,
                "Prekoračen je dodatni rok za zakašnjele predaje.");
        }

        return RezultatProvereRoka.Odbijena(
            stvarnoVremePredaje,
            primenljiviRedovniRok,
            "Istekao je primenljivi rok i zakašnjele predaje nisu dozvoljene.");
    }
}
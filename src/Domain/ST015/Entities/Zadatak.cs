namespace Studium.Domain.ST015.Entities;

public sealed class Zadatak
{
    public Guid Id { get; private set; }
    public DateTime ZajednickiRok { get; private set; }
    public bool DozvoljenoKasnjenje { get; private set; }
    public DateTime? DodatniDatumZaKasnjenje { get; private set; }

    private Zadatak() { }
    public Zadatak(Guid id, DateTime zajednickiRok)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Identifikator zadatka mora biti zadat.", nameof(id));
        ValidirajDatum(zajednickiRok, nameof(zajednickiRok));

        Id = id;
        ZajednickiRok = zajednickiRok;
    }
    public void PromeniZajednickiRok(DateTime noviZajednickiRok)
    {
        ValidirajDatum(noviZajednickiRok, nameof(noviZajednickiRok));

        if (DozvoljenoKasnjenje && DodatniDatumZaKasnjenje.HasValue
            && DodatniDatumZaKasnjenje.Value <= noviZajednickiRok)
        {
            throw new InvalidOperationException(
                "Dodatni datum za zakasnele predaje mora biti kasniji od novog zajedničkog roka.");
        }
        ZajednickiRok = noviZajednickiRok;
    }

    public void DozvoliZakasnelePredaje(DateTime doDatuma)
    {
        ValidirajDatum(doDatuma, nameof(doDatuma));
        if (doDatuma <= ZajednickiRok)
             throw new InvalidOperationException(
                "Dodatni datum za zakasnele predaje mora biti kasniji od zajedničkog roka.");
 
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
        ValidirajDatum(stvarnoVremePredaje, nameof(stvarnoVremePredaje));

      if (studentRok is not null && studentRok.ZadatakId != Id)
          throw new ArgumentException(
             "Pojedinačni rok ne pripada zadatom zadatku.", nameof(studentRok));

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

    private static void ValidirajDatum(DateTime datum, string parametar)
    {
        if (datum == default)
           throw new ArgumentException("Datum mora biti zadat.", parametar);
     }
}
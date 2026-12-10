namespace Studium.Domain.ST015.Entities;

public sealed class StudentZadatakRok
{
    public Guid StudentId { get; private set; }
    public Guid ZadatakId { get; private set; }
    public DateTime? PojedinacniRok { get; private set; }
    public DateTime? RokDorade { get; private set; }

    private StudentZadatakRok() { }
    
    public StudentZadatakRok(Guid studentId, Guid zadatakId)
    {
        if (studentId == Guid.Empty)
            throw new ArgumentException("Identifikator studenta mora biti zadat.", nameof(studentId));
        if (zadatakId == Guid.Empty)
            throw new ArgumentException("Identifikator zadatka mora biti zadat.", nameof(zadatakId));

        StudentId = studentId;
        ZadatakId = zadatakId;
    }

    public void PostaviPojedinacniRok(DateTime noviRok)
    {
        ValidirajDatum(noviRok, nameof(noviRok));
        PojedinacniRok = noviRok;
    }


    public void UkloniPojedinacniRok() => PojedinacniRok = null;
   public void PostaviRokDorade(DateTime rokDorade)
    {
        ValidirajDatum(rokDorade, nameof(rokDorade));
        RokDorade = rokDorade;
    }
    public void UkloniRokDorade() => RokDorade = null;

    public bool ImaAktivnoProduzenje(DateTime zajednickiRok)
    {
        ValidirajDatum(zajednickiRok, nameof(zajednickiRok));
        return PojedinacniRok.HasValue && PojedinacniRok.Value > zajednickiRok;
    }

    // Hijerarhija: rok dorade (važi samo za doradu) -> pojedinačni rok -> zajednički rok
    public DateTime IzracunajPrimenljiviRok(DateTime zajednickiRok, bool jeDorada = false)
    {
        ValidirajDatum(zajednickiRok, nameof(zajednickiRok));
        if (jeDorada && RokDorade.HasValue)
            return RokDorade.Value;

        return PojedinacniRok ?? zajednickiRok;
    }

    private static void ValidirajDatum(DateTime datum, string parametar)
    {
        if (datum == default)
            throw new ArgumentException("Datum roka mora biti zadat.", parametar);
    }
}
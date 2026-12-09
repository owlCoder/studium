namespace Studium.Domain.ST015.Entities;

public sealed class StudentZadatakRok
{
    public Guid StudentId { get; private set; }
    public Guid ZadatakId { get; private set; }
    public DateTime? PojedinacniRok { get; private set; }
    public DateTime? RokDorade { get; private set; }

    private StudentZadatakRok() { }
    public StudentZadatakRok(Guid studentId, Guid zadatakId) => (StudentId, ZadatakId) = (studentId, zadatakId);

    public void PostaviPojedinacniRok(DateTime noviRok) => PojedinacniRok = noviRok;
    public void PostaviRokDorade(DateTime rokDorade) => RokDorade = rokDorade;

    // Hijerarhija: rok dorade (važi samo za doradu) -> pojedinačni rok -> zajednički rok
    public DateTime IzracunajPrimenljiviRok(DateTime zajednickiRok, bool jeDorada = false)
    {
        if (jeDorada && RokDorade.HasValue)
            return RokDorade.Value;

        return PojedinacniRok ?? zajednickiRok;
    }
}
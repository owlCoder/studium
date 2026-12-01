using Domain.Common;
using Studium.Domain.Courses;

namespace ConsoleUi.Scenarios;

/// <summary>
/// Demonstracija ST-005 (odgovorni nastavnik i saradnici) nad sintetičkim podacima u memoriji:
/// dodjela odgovornog i asistenta, odbijen pokušaj da odgovorni ukloni sebe, odbijen duplikat,
/// dodjela drugog odgovornog, uspješan prekid i spisak u kome prekinut zapis ostaje sačuvan.
/// Pokretanje: <c>dotnet run --project src/ConsoleUi -- st-005</c>.
/// Uloga se zadaje ručno; provjera prijave i ovlašćenja (ST-002) još nije integrisana.
/// </summary>
public static class St005Scenario
{
    public static void Run()
    {
        Console.WriteLine("STUDIUM | ST-005: Odgovorni nastavnik i saradnici na ERS 2026/2027 (sintetički podaci u memoriji)");

        var vrijeme = new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc);
        var ersIzvodjenje = Guid.NewGuid();
        var petar = Guid.NewGuid();
        var ana = Guid.NewGuid();
        var marko = Guid.NewGuid();
        var imena = new Dictionary<Guid, string> { [petar] = "Petar", [ana] = "Ana", [marko] = "Marko" };
        var angazovanja = new List<AngazovanjeNastavnika>();

        Result Dodaj(Guid korisnik, UlogaNaPredmetu uloga)
        {
            var provjera = OdgovorniNastavnikPravila.ProveriDodjelu(angazovanja, ersIzvodjenje, korisnik);
            if (provjera.IsFailure)
                return provjera;

            var novo = AngazovanjeNastavnika.Kreiraj(ersIzvodjenje, korisnik, uloga, vrijeme);
            if (novo.IsFailure)
                return Result.Failure(novo.Error);

            angazovanja.Add(novo.Value!);
            Console.Write($"{imena[korisnik]} je {uloga}. ");
            return Result.Success();
        }

        Result Ukloni(Guid korisnik)
        {
            var a = angazovanja.FirstOrDefault(x => x.Aktivno && x.KorisnikId == korisnik);
            var provjera = OdgovorniNastavnikPravila.ProveriPrekid(angazovanja, a, izvodjenjeJeAktivno: true);
            if (provjera.IsFailure)
                return provjera;

            var prekid = a!.Prekini(vrijeme.AddDays(30));
            if (prekid.IsSuccess)
                Console.Write($"{imena[korisnik]} je uklonjen. ");
            return prekid;
        }

        void Pokusaj(string opis, Func<Result> akcija)
        {
            Console.Write($"> {opis}: ");
            var rezultat = akcija();
            Console.WriteLine(rezultat.IsSuccess ? "OK" : $"ODBIJENO - {rezultat.Error}");
        }

        void Spisak()
        {
            Console.WriteLine("  Spisak nastavnog osoblja:");
            foreach (var a in angazovanja)
                Console.WriteLine($"    {imena[a.KorisnikId],-6} {a.UlogaNaPredmetu,-18} " +
                                  (a.Aktivno ? "aktivan" : "prekinut (zapis sačuvan)"));
        }

        Pokusaj("Admin dodjeljuje Petra kao odgovornog", () => Dodaj(petar, UlogaNaPredmetu.OdgovorniNastavnik));
        Pokusaj("Petar dodaje Marka kao asistenta", () => Dodaj(marko, UlogaNaPredmetu.Asistent));
        Spisak();

        Pokusaj("Petar pokušava ukloniti sebe", () => Ukloni(petar));
        Pokusaj("Petar ponovo dodaje Marka", () => Dodaj(marko, UlogaNaPredmetu.Asistent));

        Pokusaj("Admin dodjeljuje Anu kao drugog odgovornog", () => Dodaj(ana, UlogaNaPredmetu.OdgovorniNastavnik));
        Pokusaj("Petar se sada uklanja", () => Ukloni(petar));
        Spisak();
    }
}

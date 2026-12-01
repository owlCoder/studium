using System.Text;
using Application.Courses;
using Infrastructure.Demo;
using Domain.Common;
using Studium.Domain.Courses;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("STUDIUM | Demonstracija čitanja kataloga (nije ST-003)");

var handler = new ListCoursesHandler(DemoData.CreateCourseReader());
var courses = await handler.HandleAsync();

foreach (var course in courses)
    Console.WriteLine($"{course.Code} — {course.Name}");

// ===== ST-005: Odgovorni nastavnik i saradnici (demo) =====
Console.WriteLine();
Console.WriteLine("=== ST-005: Odgovorni nastavnik i saradnici na ERS 2026/2027 ===");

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

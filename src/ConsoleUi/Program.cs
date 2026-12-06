using System.Text;
using Application.Courses;
using Infrastructure.Demo;
using Studium.Application.ST016.Queries;
using Studium.Domain.ST015.Entities;
using Studium.Domain.ST015.Repositories;
using Studium.Domain.ST016.Enums;
using Studium.Infrastructure.ST016.Repositories;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("=== STUDIUM | Demonstracija sistema (ST-016: Kalendar predmeta) ===\n");

var courseHandler = new ListCoursesHandler(DemoData.CreateCourseReader());
var courses = await courseHandler.HandleAsync();
Console.WriteLine("--- Katalog predmeta ---");
foreach (var course in courses)
    Console.WriteLine($"{course.Code} — {course.Name}");

var izvodjenjeId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
var anaId = Guid.Parse("11111111-1111-1111-1111-111111111111");
var markoId = Guid.Parse("22222222-2222-2222-2222-222222222222");
var nastavnikId = Guid.Parse("33333333-3333-3333-3333-333333333333");
var zadatakId = Guid.Parse("44444444-4444-4444-4444-444444444444");

var rokoviRepo = new DemoRokoviRepository(zadatakId, anaId);
var calendarRepo = new InMemoryCalendarReadRepository(rokoviRepo);
calendarRepo.DodajStudentaNaIzvodjenje(izvodjenjeId, anaId);
calendarRepo.DodajStudentaNaIzvodjenje(izvodjenjeId, markoId);
calendarRepo.DodajNastavnikaNaIzvodjenje(izvodjenjeId, nastavnikId);

calendarRepo.DodajZadatakNaIzvodjenje(new ZadatakNaIzvodjenju(zadatakId, izvodjenjeId, "Projektni zadatak ST-016", Objavljeno: true));
calendarRepo.DodajAktivnostNaIzvodjenje(new AktivnostIzvodjenja(
    Guid.NewGuid(), izvodjenjeId, "Predavanje: Clean Architecture", new DateTime(2026, 11, 5, 10, 0, 0), VrstaAktivnosti.Predavanje, "/predavanja/1"));
calendarRepo.DodajAktivnostNaIzvodjenje(new AktivnostIzvodjenja(
    Guid.NewGuid(), izvodjenjeId, "Odbrana KT2", new DateTime(2026, 12, 7, 8, 0, 0), VrstaAktivnosti.Odbrana, "/odbrane/kt2"));

var calendarHandler = new GetMonthlyCalendarQueryHandler(calendarRepo);

Console.WriteLine("\n--- Mesečni kalendar (Novembar 2026) — Student Ana (sa produženim rokom ST-015) ---");
foreach (var d in await calendarHandler.Handle(new GetMonthlyCalendarQuery(izvodjenjeId, anaId, 2026, 11), CancellationToken.None))
    Console.WriteLine($"[{d.VremeRoka:dd.MM.yyyy HH:mm}] {d.Tip}: {d.Naziv} ({d.Link})");

Console.WriteLine("\n--- Mesečni kalendar (Novembar 2026) — Student Marko (zajednički rok) ---");
foreach (var d in await calendarHandler.Handle(new GetMonthlyCalendarQuery(izvodjenjeId, markoId, 2026, 11), CancellationToken.None))
    Console.WriteLine($"[{d.VremeRoka:dd.MM.yyyy HH:mm}] {d.Tip}: {d.Naziv} ({d.Link})");

Console.WriteLine("\n--- Mesečni kalendar (Novembar 2026) — Nastavnik (pregled svih produženja) ---");
foreach (var d in await calendarHandler.Handle(new GetMonthlyCalendarQuery(izvodjenjeId, nastavnikId, 2026, 11), CancellationToken.None))
    Console.WriteLine($"[{d.VremeRoka:dd.MM.yyyy HH:mm}] {d.Tip}: {d.Naziv} | {d.NapomenaProduzenja ?? "-"}");

file sealed class DemoRokoviRepository(Guid zadatakId, Guid studentSaProduzenjemId) : IRokoviRepository
{
    private readonly Zadatak _zadatak = new(zadatakId, new DateTime(2026, 11, 10, 23, 59, 0));

    public Task<Zadatak?> GetZadatakAsync(Guid id, CancellationToken ct) =>
        Task.FromResult<Zadatak?>(id == zadatakId ? _zadatak : null);

    public Task<StudentZadatakRok?> GetStudentRokAsync(Guid studentId, Guid zId, CancellationToken ct)
    {
        if (zId != zadatakId || studentId != studentSaProduzenjemId)
            return Task.FromResult<StudentZadatakRok?>(null);

        var rok = new StudentZadatakRok(studentId, zId);
        rok.PostaviPojedinacniRok(new DateTime(2026, 11, 15, 23, 59, 0));
        return Task.FromResult<StudentZadatakRok?>(rok);
    }

    public Task UpdateStudentRokAsync(StudentZadatakRok studentRok) => Task.CompletedTask;
}
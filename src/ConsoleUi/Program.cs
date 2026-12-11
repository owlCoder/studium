using System.Text;
using Application.Courses;
using ConsoleUi;
using ConsoleUi.Scenarios;
using Infrastructure.Dashboard;
using Infrastructure.Demo;
using Studium.Application.ST016.Queries;
using Studium.Domain.ST015.Entities;
using Studium.Domain.ST015.Repositories;
using Studium.Domain.ST016.Enums;
using Studium.Infrastructure.ST016.Repositories;

Console.OutputEncoding = Encoding.UTF8;

var first = args.Length > 0 ? args[0] : string.Empty;

if (first == "st-016")
{
    await RunSt016DemoAsync();
    return 0;
}

if (first == "st-031-032")
    await St031St032Scenario.RunAsync();
else if (first == "st-009")
    await St009Scenario.RunAsync();
else if (first == "st-017")
    await St017Scenario.RunAsync();
else if (first == "st-013")
    await St013Scenario.RunAsync();
else if (first == "st-018")
    await St018Scenario.RunAsync();
else if (first == "st-007")
    PrintSupportedFeatures();
else if (first == "st-011")
{
    using var client = new HttpClient
    {
        BaseAddress = new Uri("http://127.0.0.1:5098"),
        Timeout = TimeSpan.FromSeconds(10)
    };
    await CreateAssignmentScenario.RunAsync(client, Console.In, Console.Out);
}
else if (first == "st-012")
{
    using var client = new HttpClient
    {
        BaseAddress = new Uri("http://127.0.0.1:5098"),
        Timeout = TimeSpan.FromSeconds(10)
    };
    await ViewOwnSubmissionScenario.RunAsync(client, Console.In, Console.Out);
}
else if (first == "--demo-baza")
    await PersistenceDemo.RunAsync();
else if (first == "--demo-st005")
    await St005Demo.RunAsync();
else if (first == "st-005")
    St005Scenario.Run();
else if (first == "--tok")
    await FullFlowDemo.RunAsync();
else if (first is "--demo-st004" or "--demo-godine" or "--sve")
    return await RunSt004Async(first);
else
    await CatalogDemo.RunAsync();

return 0;

static async Task RunSt016DemoAsync()
{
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
}

static void PrintSupportedFeatures()
{
    var created = SupportedFeatures.CreateRegistry();
    if (!created.IsSuccess)
    {
        Console.WriteLine($"Registar podržanih funkcija nije ispravan: {created.Error}");
        return;
    }

    var registry = created.Value!;
    Console.WriteLine("STUDIUM | ST-007: registar podržanih funkcija");
    Console.WriteLine("Podržane vrste aktivnosti:");
    foreach (var type in registry.SupportedActivityTypes)
        Console.WriteLine($"  {type.Code} ({type.Area})");

    foreach (var check in new[] { "assignment", "quiz" })
        Console.WriteLine($"Da li je '{check}' podržano? {(registry.IsActivitySupported(check) ? "da" : "ne")}");
}

static async Task<int> RunSt004Async(string option)
{
    if (option is "--demo-st004" or "--sve")
        await St004Demo.RunAsync();

    if (option is "--demo-godine" or "--sve")
        await AcademicYearsDemo.RunAsync();

    return 0;
}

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

    public Task UpdateStudentRokAsync(StudentZadatakRok studentRok, CancellationToken ct) => Task.CompletedTask;

    public Task<bool> DaLiNastavnikImaPravoNadZadatkomAsync(Guid nastavnikId, Guid zId, CancellationToken ct) =>
        Task.FromResult(true);
}
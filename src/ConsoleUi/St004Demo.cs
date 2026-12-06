using Application.Academic;
using Application.Access;
using Domain.Academic;
using Domain.Common;
using Infrastructure.Academic;
using Infrastructure.Demo;

namespace ConsoleUi;

/// <summary>
/// Demo scenario za ST-004: otvaranje akademske godine i izvođenja predmeta,
/// prelazi stanja izvođenja (U pripremi → Aktivno → Završeno) i arhiviranje.
/// Prikazani su i odbijeni pokušaji (nedozvoljen prelaz, pogrešna uloga, arhiviranje aktivnog).
/// Greške se prikazuju iz Result-a, bez try/catch.
/// Pokretanje: dotnet run --project src/ConsoleUi -- --demo-st004
/// </summary>
public static class St004Demo
{
    public static async Task RunAsync()
    {
        Console.WriteLine();
        Console.WriteLine("--- Demo ST-004: akademske godine i izvođenja ---");

        var courseReader = DemoData.CreateCourseReader();
        var yearRepository = new InMemoryAcademicYearRepository();
        var offeringRepository = new InMemoryCourseOfferingRepository();

        var createYear = new CreateAcademicYearHandler(yearRepository);
        var createOffering = new CreateCourseOfferingHandler(
            offeringRepository, yearRepository, courseReader);
        var changeState = new ChangeOfferingStateHandler(offeringRepository);
        var archive = new ArchiveCourseOfferingHandler(offeringRepository);

        var admin = new UserContext(Guid.NewGuid(), UserRole.Administrator);
        var student = new UserContext(Guid.NewGuid(), UserRole.Student);

        var course = (await courseReader.ListAsync()).First(c => c.IsActive);

        Console.WriteLine("1. Otvori akademsku godinu 2026/2027");
        var yearResult = await createYear.HandleAsync(new CreateAcademicYearCommand(admin,
    "2026/2027", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30)));
        var yearId = yearResult.Value;
        Print(yearResult, $"Godina otvorena (id {yearId}).");

        Console.WriteLine($"2. Administrator otvara izvođenje predmeta {course.Code} u godini 2026/2027");
        var created = await createOffering.HandleAsync(
            new CreateCourseOfferingCommand(admin, course.Id, yearId));
        Print(created, $"Izvođenje otvoreno (id {created.Value}), stanje: U pripremi.");

        Console.WriteLine("3. Pokušaj otvoriti isto izvođenje ponovo");
        var duplicate = await createOffering.HandleAsync(
            new CreateCourseOfferingCommand(admin, course.Id, yearId));
        Print(duplicate, "Izvođenje otvoreno.");

        Console.WriteLine("4. Student pokušava da otvori izvođenje");
        var byStudent = await createOffering.HandleAsync(
            new CreateCourseOfferingCommand(student, course.Id, yearId));
        Print(byStudent, "Izvođenje otvoreno.");

        var offeringId = created.Value;

        Console.WriteLine("5. Administrator aktivira izvođenje (U pripremi → Aktivno)");
        Print(await changeState.HandleAsync(
            new ChangeOfferingStateCommand(admin, offeringId, OfferingState.Active)),
            "Izvođenje je sada Aktivno.");

        Console.WriteLine("6. Administrator pokušava da vrati izvođenje u pripremu");
        Print(await changeState.HandleAsync(
            new ChangeOfferingStateCommand(admin, offeringId, OfferingState.InPreparation)),
            "Izvođenje vraćeno u pripremu.");

        Console.WriteLine("7. Student pokušava da završi izvođenje");
        Print(await changeState.HandleAsync(
            new ChangeOfferingStateCommand(student, offeringId, OfferingState.Completed)),
            "Izvođenje završeno.");

        Console.WriteLine("8. Administrator pokušava da arhivira aktivno izvođenje");
        Print(await archive.HandleAsync(
            new ArchiveCourseOfferingCommand(admin, offeringId)),
            "Izvođenje arhivirano.");

        Console.WriteLine("9. Administrator završava izvođenje (Aktivno → Završeno)");
        Print(await changeState.HandleAsync(
            new ChangeOfferingStateCommand(admin, offeringId, OfferingState.Completed)),
            "Izvođenje je sada Završeno.");

        Console.WriteLine("10. Administrator arhivira završeno izvođenje");
        Print(await archive.HandleAsync(
            new ArchiveCourseOfferingCommand(admin, offeringId)),
            "Izvođenje arhivirano.");

        Console.WriteLine("11. Administrator pokušava ponovo da arhivira isto izvođenje");
        Print(await archive.HandleAsync(
            new ArchiveCourseOfferingCommand(admin, offeringId)),
            "Izvođenje arhivirano.");

        Console.WriteLine("12. Administrator pokušava da promeni stanje arhiviranog izvođenja");
        Print(await changeState.HandleAsync(
            new ChangeOfferingStateCommand(admin, offeringId, OfferingState.Active)),
            "Stanje promenjeno.");
    }

    private static void Print(Result result, string successMessage)
    {
        Console.WriteLine(result.IsSuccess
            ? $"   {successMessage}"
            : $"   ODBIJENO: {result.Error}");
    }
}

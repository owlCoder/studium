using Application.Academic;
using Application.Access;
using Domain.Common;
using Infrastructure.Academic;
using Infrastructure.Demo;

namespace ConsoleUi;

/// <summary>
/// Demo scenario za ST-004: otvaranje akademske godine i izvođenja predmeta.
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

        var admin = new UserContext(Guid.NewGuid(), UserRole.Administrator);
        var student = new UserContext(Guid.NewGuid(), UserRole.Student);

        var course = (await courseReader.ListAsync()).First(c => c.IsActive);

        Console.WriteLine("1. Otvori akademsku godinu 2026/2027");
        var yearResult = await createYear.HandleAsync(new CreateAcademicYearCommand(
            admin, "2026/2027", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30)));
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
    }

    private static void Print(Result result, string successMessage)
    {
        Console.WriteLine(result.IsSuccess
            ? $"   {successMessage}"
            : $"   ODBIJENO: {result.Error}");
    }
}

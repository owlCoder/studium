using Application.Academic;
using Application.Access;
using Domain.Academic;
using Domain.Common;
using Infrastructure.Academic;
using Infrastructure.Demo;

namespace ConsoleUi;

/// <summary>
/// Demo scenario za ST-004: pretraga izvođenja po stanju (samo administrator).
/// Prikazani su uspešni ishodi, arhivirana izvođenja, prazan rezultat i odbijeni pokušaji.
/// Greške se prikazuju iz Result-a, bez try/catch.
/// Pokretanje: dotnet run --project src/ConsoleUi -- --demo-pretraga
/// </summary>
public static class OfferingSearchDemo
{
    public static async Task RunAsync()
    {
        Console.WriteLine();
        Console.WriteLine("--- Demo ST-004: pretraga izvođenja po stanju ---");

        var courseReader = DemoData.CreateCourseReader();
        var yearRepository = new InMemoryAcademicYearRepository();
        var offeringRepository = new InMemoryCourseOfferingRepository();

        var createYear = new CreateAcademicYearHandler(yearRepository);
        var createOffering = new CreateCourseOfferingHandler(
            offeringRepository, yearRepository, courseReader);
        var changeState = new ChangeOfferingStateHandler(offeringRepository);
        var archive = new ArchiveCourseOfferingHandler(offeringRepository);
        var search = new SearchOfferingsByStateHandler(offeringRepository);

        var admin = new UserContext(Guid.NewGuid(), UserRole.Administrator);
        var student = new UserContext(Guid.NewGuid(), UserRole.Student);

        var courseNames = (await courseReader.ListAsync()).ToDictionary(c => c.Id, c => c.Code);
        var yearLabels = new Dictionary<Guid, string>();

        Console.WriteLine("1. Priprema: dve godine i tri izvođenja");
        var year1 = await createYear.HandleAsync(new CreateAcademicYearCommand(
            admin, "2026/2027", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30)));
        Print(year1, "Godina 2026/2027 otvorena.");
        yearLabels[year1.Value] = "2026/2027";

        var year2 = await createYear.HandleAsync(new CreateAcademicYearCommand(
            admin, "2027/2028", new DateTime(2027, 10, 1), new DateTime(2028, 9, 30)));
        Print(year2, "Godina 2027/2028 otvorena.");
        yearLabels[year2.Value] = "2027/2028";

        var ersFirst = await createOffering.HandleAsync(
            new CreateCourseOfferingCommand(admin, DemoData.ErsId, year1.Value));
        Print(ersFirst, "ERS 2026/2027 otvoreno.");
        var oibFirst = await createOffering.HandleAsync(
            new CreateCourseOfferingCommand(admin, DemoData.OibId, year1.Value));
        Print(oibFirst, "OIB 2026/2027 otvoreno.");
        var ersSecond = await createOffering.HandleAsync(
            new CreateCourseOfferingCommand(admin, DemoData.ErsId, year2.Value));
        Print(ersSecond, "ERS 2027/2028 otvoreno (ostaje U pripremi).");

        Console.WriteLine("2. Prelazi stanja: ERS 2026/2027 → Završeno i arhivirano, OIB 2026/2027 → Aktivno");
        Print(await changeState.HandleAsync(
            new ChangeOfferingStateCommand(admin, ersFirst.Value, OfferingState.Active)), "ERS 2026/2027: Aktivno.");
        Print(await changeState.HandleAsync(
            new ChangeOfferingStateCommand(admin, ersFirst.Value, OfferingState.Completed)), "ERS 2026/2027: Završeno.");
        Print(await archive.HandleAsync(
            new ArchiveCourseOfferingCommand(admin, ersFirst.Value)), "ERS 2026/2027: arhivirano.");
        Print(await changeState.HandleAsync(
            new ChangeOfferingStateCommand(admin, oibFirst.Value, OfferingState.Active)), "OIB 2026/2027: Aktivno.");

        string Describe(CourseOffering o) =>
            $"{courseNames.GetValueOrDefault(o.CourseId, "?")} {yearLabels.GetValueOrDefault(o.AcademicYearId, "?")}";

        Console.WriteLine("3. Pretraga po stanju");
        await SearchAndPrintAsync(search, Describe, "   a) U pripremi", admin, OfferingState.InPreparation, false);
        await SearchAndPrintAsync(search, Describe, "   b) Aktivno", admin, OfferingState.Active, false);
        await SearchAndPrintAsync(search, Describe, "   c) Završeno, bez arhiviranih", admin, OfferingState.Completed, false);
        await SearchAndPrintAsync(search, Describe, "   d) Završeno, sa arhiviranim", admin, OfferingState.Completed, true);

        Console.WriteLine("4. Odbijeni pokušaji");
        await SearchAndPrintAsync(search, Describe, "   a) Student pretražuje", student, OfferingState.Active, false);
        await SearchAndPrintAsync(search, Describe, "   b) Nepoznato stanje", admin, (OfferingState)99, false);
    }

    private static async Task SearchAndPrintAsync(
        SearchOfferingsByStateHandler search,
        Func<CourseOffering, string> describe,
        string title,
        UserContext user,
        OfferingState state,
        bool includeArchived)
    {
        Console.WriteLine(title);
        var result = await search.HandleAsync(new SearchOfferingsByStateQuery(user, state, includeArchived));

        if (result.IsFailure)
        {
            Console.WriteLine($"      ODBIJENO - {result.Error}");
            return;
        }

        if (result.Value!.Count == 0)
        {
            Console.WriteLine($"      Nema izvođenja u stanju '{AcademicYearOverviewText.StateName(state)}'.");
            return;
        }

        foreach (var offering in result.Value)
        {
            var archived = offering.IsArchived ? $" | {AcademicYearOverviewText.ArchivedMark}" : string.Empty;
            Console.WriteLine(
                $"      {describe(offering)} | {AcademicYearOverviewText.StateName(offering.State)}{archived}");
        }
    }

    private static void Print(Result result, string successMessage)
    {
        Console.WriteLine(result.IsSuccess ? $"   {successMessage}" : $"   ODBIJENO - {result.Error}");
    }
}

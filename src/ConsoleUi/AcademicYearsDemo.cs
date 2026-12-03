
using Application.Academic;
using Application.Access;
using Domain.Academic;
using Domain.Common;
using Infrastructure.Academic;

namespace ConsoleUi;

/// <summary>
/// Demonstracija ST-004 (akademske godine):
/// kreiranje, lista, pretraga i izmena.
/// </summary>
public static class AcademicYearsDemo
{
    private const string DateFormat = "dd.MM.yyyy. HH:mm";

    public static async Task RunAsync()
    {
        var repository = new InMemoryAcademicYearRepository();

        var create = new CreateAcademicYearHandler(repository);
        var list = new ListAcademicYearsHandler(repository);
        var update = new UpdateAcademicYearHandler(repository);
        var admin = new UserContext(Guid.NewGuid(), UserRole.Administrator);


        Console.WriteLine();
        Console.WriteLine("=== ST-004 | Akademske godine ===");

        // 1. Kreiranje dve akademske godine

        Console.WriteLine("\n1) Kreiranje dve godine");

        var createResult1 = await create.HandleAsync(admin,
            new CreateAcademicYearCommand(
                "2026/2027",
                new DateTime(2026, 10, 1),
                new DateTime(2027, 9, 30)));

        if (createResult1.IsFailure)
        {
            Console.WriteLine($"Greška: {createResult1.Error}");
            return;
        }

        var id1 = createResult1.Value!;

        var createResult2 = await create.HandleAsync(admin,
            new CreateAcademicYearCommand(
                "2027/2028",
                new DateTime(2027, 10, 1),
                new DateTime(2028, 9, 30)));

        if (createResult2.IsFailure)
        {
            Console.WriteLine($"Greška: {createResult2.Error}");
            return;
        }

        var id2 = createResult2.Value!;

        Console.WriteLine("Kreirane.");

        // 2. Prikaz svih akademskih godina

        Console.WriteLine("\n2) Lista");

        PrintYears(await list.HandleAsync());

        // 3. Odbijeni unosi pri kreiranju

        Console.WriteLine(
            "\n3) Odbijeni unosi pri kreiranju (podaci ostaju nepromenjeni)");

        await ExpectRejectedAsync(
            "Duplikat oznake (sa razmacima)",
            async () => (Result)await create.HandleAsync(admin,
                new CreateAcademicYearCommand(
                    " 2026/2027 ",
                    new DateTime(2030, 10, 1),
                    new DateTime(2031, 9, 30))));

        await ExpectRejectedAsync(
            "Pocetak posle kraja",
            async () => (Result)await create.HandleAsync(admin,
                new CreateAcademicYearCommand(
                    "2028/2029",
                    new DateTime(2029, 9, 30),
                    new DateTime(2028, 10, 1))));

        await ExpectRejectedAsync(
            "Prazna oznaka",
            async () => (Result)await create.HandleAsync(admin,
                new CreateAcademicYearCommand(
                    "   ",
                    new DateTime(2029, 10, 1),
                    new DateTime(2030, 9, 30))));

        // 4. Pretraga

        Console.WriteLine("\n4) Pretraga po oznaci: '2028'");

        PrintYears(await list.HandleAsync("2028"));

        // 5. Uspešna izmena akademske godine

        Console.WriteLine(
            "\n5) Izmena godine 2027/2028 (novi krajnji datum)");

        var updateResult = await update.HandleAsync(admin,
            new UpdateAcademicYearCommand(
                id2,
                "2027/2028",
                new DateTime(2027, 10, 1),
                new DateTime(2028, 10, 15)));

        if (updateResult.IsSuccess)
        {
            Console.WriteLine("Izmena uspešna.");
        }
        else
        {
            Console.WriteLine($"Greška pri izmeni: {updateResult.Error}");
        }

        PrintYears(await list.HandleAsync());

        // 6. Odbijene izmene

        Console.WriteLine("\n6) Odbijene izmene (stanje ostaje isto)");

        await ExpectRejectedAsync(
            "Oznaka vec zauzeta drugom godinom",
            () => update.HandleAsync(admin,
                new UpdateAcademicYearCommand(
                    id2,
                    "2026/2027",
                    new DateTime(2027, 10, 1),
                    new DateTime(2028, 9, 30))));

        await ExpectRejectedAsync(
            "Pocetak posle kraja",
            () => update.HandleAsync(admin,
                new UpdateAcademicYearCommand(
                    id1,
                    "2026/2027",
                    new DateTime(2027, 9, 30),
                    new DateTime(2026, 10, 1))));

        await ExpectRejectedAsync(
            "Nepostojeca godina",
            () => update.HandleAsync(admin,
                new UpdateAcademicYearCommand(
                    Guid.NewGuid(),
                    "2099/2100",
                    new DateTime(2099, 10, 1),
                    new DateTime(2100, 9, 30))));

        // 7. Prikaz stanja nakon odbijenih izmena

        Console.WriteLine("\n7) Stanje posle odbijenih izmena");

        PrintYears(await list.HandleAsync());
    }

    private static void PrintYears(IReadOnlyList<AcademicYear> years)
    {
        if (years.Count == 0)
        {
            Console.WriteLine("  (nema rezultata)");
            return;
        }

        foreach (var year in years)
        {
            Console.WriteLine(
                $"  {year.Label}  " +
                $"{year.StartsAt.ToString(DateFormat)} - " +
                $"{year.EndsAt.ToString(DateFormat)}");
        }
    }

    private static async Task ExpectRejectedAsync(
        string title,
        Func<Task<Result>> action)
    {
        var result = await action();

        if (result.IsFailure)
        {
            Console.WriteLine($"  ODBIJENO - {title}: {result.Error}");
        }
        else
        {
            Console.WriteLine(
                $"  [GRESKA DEMOA] {title}: operacija je prosla, a nije smela.");
        }
    }
}

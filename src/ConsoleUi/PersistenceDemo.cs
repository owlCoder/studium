using Domain.Academic;
using Infrastructure.Persistence;

namespace ConsoleUi;

/// <summary>
/// Demo trajnog čuvanja (ST-004, KT2): pokreni dvaput. Prvi put upisuje godinu i izvođenje,
/// drugi put ih čita iz fajla, bez ikakvog podatka u memoriji.
/// Pokretanje: dotnet run --project src/ConsoleUi -- --demo-baza
/// Brisanje podataka za novi početak: obriši fajl data/studium-demo.db
/// </summary>
public static class PersistenceDemo
{
    private static readonly Guid ErsId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static async Task RunAsync()
    {
        var path = Path.Combine("data", "studium-demo.db");
        var existed = File.Exists(path);

        Console.WriteLine();
        Console.WriteLine("--- Demo trajnog čuvanja (ST-004) ---");
        Console.WriteLine($"Baza: {Path.GetFullPath(path)} ({(existed ? "postoji od ranije" : "nova")})");

        var created = SqliteStore.Create(path);
        if (created.IsFailure)
        {
            Console.WriteLine($"   Baza nije dostupna: {created.Error}");
            return;
        }

        var store = created.Value!; var years = new SqliteAcademicYearRepository(store);
        var offerings = new SqliteCourseOfferingRepository(store);

        var saved = await years.ListAsync();
        if (saved.Count == 0)
        {
            Console.WriteLine("1. Baza je prazna: upisujem akademsku godinu 2026/2027 i izvođenje.");
            var year = AcademicYear.Create(
                Guid.NewGuid(), "2026/2027", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30));
            if (year.IsFailure || !await years.TryAddAsync(year.Value!))
            {
                Console.WriteLine($"   ODBIJENO: {year.Error}");
                return;
            }

            var offering = CourseOffering.Create(Guid.NewGuid(), ErsId, year.Value!.Id);
            var added = offering.IsSuccess && await offerings.TryAddAsync(offering.Value!);
            Console.WriteLine(added
                ? "   Upisano. Pokreni demo ponovo: podaci treba da ostanu."
                : $"   ODBIJENO: {offering.Error}");
            return;
        }

        Console.WriteLine("1. Podaci iz prethodnog pokretanja su sačuvani:");
        foreach (var year in saved)
        {
            Console.WriteLine($"   Godina {year.Label}: {year.StartsAt:dd.MM.yyyy.} - {year.EndsAt:dd.MM.yyyy.}");
            var exists = await offerings.ExistsAsync(ErsId, year.Id);
            Console.WriteLine($"   Izvođenje predmeta ERS u toj godini: {(exists ? "postoji" : "ne postoji")}");
        }

        Console.WriteLine("2. Pokušaj duplikata iste oznake godine:");
        var duplicate = AcademicYear.Create(
            Guid.NewGuid(), saved[0].Label.ToLowerInvariant(), saved[0].StartsAt, saved[0].EndsAt);
        var accepted = duplicate.IsSuccess && await years.TryAddAsync(duplicate.Value!);
        Console.WriteLine(accepted ? "   Upisano (ne bi smelo)." : "   ODBIJENO: oznaka godine već postoji.");
    }
}

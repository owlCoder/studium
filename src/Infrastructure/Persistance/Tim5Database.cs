using Domain.Common;
using Infrastructure.Demo;

namespace Infrastructure.Persistence;

/// <summary>
/// ST-004 i ST-005 (tim 5): jedno mesto koje priprema bazu tima za rad.
/// Otvara SQLite fajl (SqliteStore pravi folder i tabele ako ih nema), a praznu bazu puni
/// početnim podacima iz InitialAcademicData. Puna baza se ne dira, pa nema duplikata.
/// Koriste ga Api (Program.cs) i ConsoleUi (--tok). Greške se vraćaju kroz Result.
/// </summary>
public static class Tim5Database
{
    public static async Task<Result<SqliteStore>> OpenAsync(
        string databasePath,
        CancellationToken cancellationToken = default)
    {
        // 1. Otvaranje baze i pravljenje tabela
        var opened = SqliteStore.Create(databasePath);
        if (opened.IsFailure || opened.Value is not SqliteStore store)
        {
            return Result<SqliteStore>.Failure(opened.Error);
        }

        // 2. Početni podaci, samo ako je baza prazna
        var seeded = await InitialAcademicData.SeedAsync(
            new SqliteAcademicYearRepository(store),
            new SqliteCourseOfferingRepository(store),
            new SqliteTeachingAssignmentRepository(store),
            cancellationToken);
        if (seeded.IsFailure)
        {
            return Result<SqliteStore>.Failure(seeded.Error);
        }

        return Result<SqliteStore>.Success(store);
    }
}

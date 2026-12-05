using System.Data.Common;
using Application.Academic;
using Domain.Academic;
using Domain.Courses;
using Microsoft.Data.Sqlite;

namespace Infrastructure.Persistence;

/// <summary>
/// Trajno skladište izvođenja (ST-004). Implementira iste ugovore kao InMemoryCourseOfferingRepository:
/// ICourseOfferingRepository, ICourseOfferingLookup (ST-003) i IOfferingStateReader (ST-006).
/// Par (predmet, godina) je jedinstven u samoj bazi, pa i dva istovremena zahteva daju samo jedno izvođenje.
/// </summary>
public sealed class SqliteCourseOfferingRepository
    : ICourseOfferingRepository, ICourseOfferingLookup, IOfferingStateReader
{
    private const string Columns = "Id, CourseId, AcademicYearId, State, IsArchived";

    private readonly SqliteStore _store;

    public SqliteCourseOfferingRepository(SqliteStore store)
    {
        _store = store;
    }

    public async Task<bool> ExistsAsync(Guid courseId, Guid academicYearId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT 1 FROM CourseOfferings WHERE CourseId = $course AND AcademicYearId = $year LIMIT 1;";
        command.Parameters.AddWithValue("$course", SqliteStore.ToText(courseId));
        command.Parameters.AddWithValue("$year", SqliteStore.ToText(academicYearId));
        return await command.ExecuteScalarAsync(cancellationToken) is not null;
    }

    public async Task<CourseOffering?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM CourseOfferings WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", SqliteStore.ToText(id));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Read(reader) : null;
    }

    /// <summary>
    /// Upisuje izvođenje ako par (predmet, godina) ne postoji. Vraća false za duplikat.
    /// Godina mora postojati (strani ključ); to proverava CreateCourseOfferingHandler pre upisa.
    /// </summary>
    public async Task<bool> TryAddAsync(CourseOffering offering, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "INSERT INTO CourseOfferings (Id, CourseId, AcademicYearId, State, IsArchived) " +
            "VALUES ($id, $course, $year, $state, $archived);";
        command.Parameters.AddWithValue("$id", SqliteStore.ToText(offering.Id));
        command.Parameters.AddWithValue("$course", SqliteStore.ToText(offering.CourseId));
        command.Parameters.AddWithValue("$year", SqliteStore.ToText(offering.AcademicYearId));
        command.Parameters.AddWithValue("$state", (int)offering.State);
        command.Parameters.AddWithValue("$archived", offering.IsArchived ? 1 : 0);

        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
            return true;
        }
        catch (SqliteException exception) when (SqliteStore.IsUniqueViolation(exception))
        {
            return false;
        }
    }

    // Čuva promenu stanja ili arhiviranje. Vraća false ako izvođenje ne postoji.
    public async Task<bool> UpdateAsync(CourseOffering offering, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE CourseOfferings SET State = $state, IsArchived = $archived WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", SqliteStore.ToText(offering.Id));
        command.Parameters.AddWithValue("$state", (int)offering.State);
        command.Parameters.AddWithValue("$archived", offering.IsArchived ? 1 : 0);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    // ST-003: predmet ima aktivno izvođenje ako je bar jedno izvođenje u stanju Aktivno.
    public bool HasActiveOfferings(Guid courseId)
    {
        using var connection = _store.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1 FROM CourseOfferings WHERE CourseId = $course AND State = $active LIMIT 1;";
        command.Parameters.AddWithValue("$course", SqliteStore.ToText(courseId));
        command.Parameters.AddWithValue("$active", (int)OfferingState.Active);
        return command.ExecuteScalar() is not null;
    }

    // ST-006 i ostali: stanje izvođenja, ili null ako izvođenje ne postoji.
    public async Task<OfferingState?> GetStateAsync(Guid offeringId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT State FROM CourseOfferings WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", SqliteStore.ToText(offeringId));

        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value is null ? null : (OfferingState)Convert.ToInt32(value);
    }

    /// <summary>
    /// Domen nema javni konstruktor za postojeće stanje, pa se izvođenje vraća istim dozvoljenim prelazima
    /// kojima je i nastalo (U pripremi → Aktivno → Završeno → arhivirano). Domen ostaje nepromenjen.
    /// </summary>
    private static CourseOffering Read(DbDataReader reader)
    {
        var state = (OfferingState)reader.GetInt32(3);
        var archived = reader.GetInt32(4) == 1;

        var created = CourseOffering.Create(
            Guid.Parse(reader.GetString(0)),
            Guid.Parse(reader.GetString(1)),
            Guid.Parse(reader.GetString(2)));
        Require(created.IsSuccess, created.Error);
        var offering = created.Value!;

        if (state is OfferingState.Active or OfferingState.Completed)
        {
            var toActive = offering.ChangeState(OfferingState.Active);
            Require(toActive.IsSuccess, toActive.Error);
        }

        if (state == OfferingState.Completed)
        {
            var toCompleted = offering.ChangeState(OfferingState.Completed);
            Require(toCompleted.IsSuccess, toCompleted.Error);
        }

        if (archived)
        {
            var archive = offering.Archive();
            Require(archive.IsSuccess, archive.Error);
        }

        return offering;
    }

    private static void Require(bool condition, string error)
    {
        if (!condition)
        {
            throw new InvalidDataException($"Oštećen zapis izvođenja: {error}");
        }
    }
}

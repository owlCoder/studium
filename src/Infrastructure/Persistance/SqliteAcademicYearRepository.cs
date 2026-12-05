using System.Data.Common;
using Application.Academic;
using Domain.Academic;
using Microsoft.Data.Sqlite;

namespace Infrastructure.Persistence;

/// <summary>
/// Trajno skladište akademskih godina (ST-004). Isti ugovor kao InMemoryAcademicYearRepository:
/// duplikat oznake se vraća kao false, bez izuzetka; odbijena operacija ne menja podatke.
/// </summary>
public sealed class SqliteAcademicYearRepository : IAcademicYearRepository
{
    private readonly SqliteStore _store;

    public SqliteAcademicYearRepository(SqliteStore store)
    {
        _store = store;
    }

    public async Task<bool> ExistsByLabelAsync(string label, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1 FROM AcademicYears WHERE LabelKey = $key LIMIT 1;";
        command.Parameters.AddWithValue("$key", KeyOf(label));
        return await command.ExecuteScalarAsync(cancellationToken) is not null;
    }

    public async Task<AcademicYear?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Label, StartsAt, EndsAt FROM AcademicYears WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", SqliteStore.ToText(id));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Read(reader) : null;
    }

    public async Task<bool> TryAddAsync(AcademicYear year, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "INSERT INTO AcademicYears (Id, Label, LabelKey, StartsAt, EndsAt) " +
            "VALUES ($id, $label, $key, $starts, $ends);";
        Bind(command, year);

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

    public async Task<IReadOnlyList<AcademicYear>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Label, StartsAt, EndsAt FROM AcademicYears ORDER BY StartsAt;";

        var years = new List<AcademicYear>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            years.Add(Read(reader));
        }

        return years;
    }

    // Vraca false ako godina ne postoji ili je oznaka zauzeta drugom godinom.
    public async Task<bool> TryUpdateAsync(AcademicYear year, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "UPDATE AcademicYears SET Label = $label, LabelKey = $key, StartsAt = $starts, EndsAt = $ends " +
            "WHERE Id = $id;";
        Bind(command, year);

        try
        {
            return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
        }
        catch (SqliteException exception) when (SqliteStore.IsUniqueViolation(exception))
        {
            return false;
        }
    }

    private static string KeyOf(string label) => label.Trim().ToUpperInvariant();

    private static void Bind(SqliteCommand command, AcademicYear year)
    {
        command.Parameters.AddWithValue("$id", SqliteStore.ToText(year.Id));
        command.Parameters.AddWithValue("$label", year.Label);
        command.Parameters.AddWithValue("$key", KeyOf(year.Label));
        command.Parameters.AddWithValue("$starts", SqliteStore.ToText(year.StartsAt));
        command.Parameters.AddWithValue("$ends", SqliteStore.ToText(year.EndsAt));
    }

    private static AcademicYear Read(DbDataReader reader)
    {
        var created = AcademicYear.Create(
            Guid.Parse(reader.GetString(0)),
            reader.GetString(1),
            SqliteStore.ParseDateTime(reader.GetString(2)),
            SqliteStore.ParseDateTime(reader.GetString(3)));

        // Ne bi smelo da se desi: baza ima ista pravila kao domen. Oštećen zapis je stvarna greška.
        return created.IsSuccess
            ? created.Value!
            : throw new InvalidDataException($"Oštećen zapis akademske godine: {created.Error}");
    }
}

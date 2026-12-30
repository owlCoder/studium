using System.Data.Common;
using System.Globalization;
using Application.Academic;
using Domain.Academic;
using Domain.Common;
using Microsoft.Data.Sqlite;

namespace Infrastructure.Persistence;

public sealed class SqliteAcademicYearRepository : IAcademicYearRepository
{
    private readonly SqliteStore _store;

    public SqliteAcademicYearRepository(SqliteStore store)
    {
        _store = store;
    }

    public async Task<bool> ExistsByLabelAsync(
        string label, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        command.CommandText =
            "SELECT 1 FROM AcademicYears WHERE LabelKey = $key LIMIT 1;";

        command.Parameters.AddWithValue("$key", KeyOf(label));

        await using var reader =
            await command.ExecuteReaderAsync(cancellationToken);

        return await reader.ReadAsync(cancellationToken);
    }

    public async Task<Result<IReadOnlyList<AcademicYear>>> ListByIdAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        command.CommandText =
            "SELECT Id, Label, StartsAt, EndsAt FROM AcademicYears WHERE Id = $id;";

        command.Parameters.AddWithValue("$id", SqliteStore.ToText(id));

        var years = new List<AcademicYear>();

        await using var reader =
            await command.ExecuteReaderAsync(cancellationToken);

        if (await reader.ReadAsync(cancellationToken))
        {
            var result = Read(reader);

            if (result.IsFailure)
            {
                return Result<IReadOnlyList<AcademicYear>>.Failure(
                    result.Error, Array.Empty<AcademicYear>());
            }

            years.Add(result.Value!);
        }

        return Result<IReadOnlyList<AcademicYear>>.Success(years);
    }

    public async Task<bool> TryAddAsync(
        AcademicYear year, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        command.CommandText =
            "INSERT OR IGNORE INTO AcademicYears " +
            "(Id, Label, LabelKey, StartsAt, EndsAt) " +
            "VALUES ($id, $label, $key, $starts, $ends);";

        Bind(command, year);

        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<IReadOnlyList<AcademicYear>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        command.CommandText =
            "SELECT Id, Label, StartsAt, EndsAt FROM AcademicYears ORDER BY StartsAt;";

        var years = new List<AcademicYear>();

        await using var reader =
            await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var result = Read(reader);

            if (result.IsSuccess)
            {
                years.Add(result.Value!);
            }
        }

        return years;
    }

    public async Task<bool> TryUpdateAsync(
        AcademicYear year, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        command.CommandText =
            "UPDATE OR IGNORE AcademicYears SET " +
            "Label = $label, LabelKey = $key, " +
            "StartsAt = $starts, EndsAt = $ends WHERE Id = $id;";

        Bind(command, year);

        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private static string KeyOf(string label) =>
        label.Trim().ToUpperInvariant();

    private static void Bind(SqliteCommand command, AcademicYear year)
    {
        command.Parameters.AddWithValue("$id", SqliteStore.ToText(year.Id));
        command.Parameters.AddWithValue("$label", year.Label);
        command.Parameters.AddWithValue("$key", KeyOf(year.Label));
        command.Parameters.AddWithValue("$starts", SqliteStore.ToText(year.StartsAt));
        command.Parameters.AddWithValue("$ends", SqliteStore.ToText(year.EndsAt));
    }

    private static Result<AcademicYear> Read(DbDataReader reader)
    {
        if (!Guid.TryParse(reader.GetString(0), out var id))
        {
            return Result<AcademicYear>.Failure(
                "Neispravan identifikator akademske godine.");
        }

        if (!DateTime.TryParse(
                reader.GetString(2),
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var startsAt) ||
            !DateTime.TryParse(
                reader.GetString(3),
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var endsAt))
        {
            return Result<AcademicYear>.Failure(
                "Neispravni datumi akademske godine.");
        }

        return AcademicYear.Create(
            id, reader.GetString(1), startsAt, endsAt);
    }
}

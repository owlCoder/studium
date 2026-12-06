using System.Data.Common;
using Application.Staff;
using Domain.Staff;
using Microsoft.Data.Sqlite;

namespace Infrastructure.Persistence;

/// <summary>
/// Trajno skladište angažovanja nastavnika i saradnika (ST-005). Isti ugovor kao InMemoryTeachingAssignmentRepository.
/// Uklanjanje je meko brisanje: red ostaje sa RemovedBy/RemovedAt, pa autorstvo ranijih zapisa ostaje.
/// Jedno aktivno angažovanje po (izvođenje, korisnik) čuva parcijalni UNIQUE indeks u bazi.
/// </summary>
public sealed class SqliteTeachingAssignmentRepository : ITeachingAssignmentRepository
{
    private const string Columns = "Id, OfferingId, UserId, Responsibility, RemovedBy, RemovedAt";
    private static readonly string NoOne = SqliteStore.ToText(Guid.Empty);

    private readonly SqliteStore _store;

    public SqliteTeachingAssignmentRepository(SqliteStore store)
    {
        _store = store;
    }

    public async Task<TeachingAssignment?> GetActiveAsync(
        Guid offeringId, Guid userId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            $"SELECT {Columns} FROM TeachingAssignments " +
            "WHERE OfferingId = $offering AND UserId = $user AND RemovedBy = $none;";
        command.Parameters.AddWithValue("$offering", SqliteStore.ToText(offeringId));
        command.Parameters.AddWithValue("$user", SqliteStore.ToText(userId));
        command.Parameters.AddWithValue("$none", NoOne);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Read(reader) : null;
    }

    public async Task<IReadOnlyList<TeachingAssignment>> ListActiveByOfferingAsync(
        Guid offeringId, CancellationToken cancellationToken = default)
    {
        return await ListAsync(offeringId, onlyActive: true, cancellationToken);
    }

    /// <summary>Svi redovi izvođenja, uključujući uklonjene (za proveru autorstva).</summary>
    public async Task<IReadOnlyList<TeachingAssignment>> ListAllByOfferingAsync(
        Guid offeringId, CancellationToken cancellationToken = default)
    {
        return await ListAsync(offeringId, onlyActive: false, cancellationToken);
    }

    /// <summary>Atomično dodavanje: vraća false ako korisnik već ima aktivno angažovanje na izvođenju.</summary>
    public async Task<bool> TryAddAsync(
        TeachingAssignment assignment, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            $"INSERT INTO TeachingAssignments ({Columns}) " +
            "VALUES ($id, $offering, $user, $responsibility, $removedBy, $removedAt);";
        Bind(command, assignment);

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

    /// <summary>Vraća false ako angažovanje ne postoji.</summary>
    public async Task<bool> UpdateAsync(
        TeachingAssignment assignment, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "UPDATE TeachingAssignments SET OfferingId = $offering, UserId = $user, " +
            "Responsibility = $responsibility, RemovedBy = $removedBy, RemovedAt = $removedAt " +
            "WHERE Id = $id;";
        Bind(command, assignment);

        try
        {
            return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
        }
        catch (SqliteException exception) when (SqliteStore.IsUniqueViolation(exception))
        {
            return false;
        }
    }

    private async Task<IReadOnlyList<TeachingAssignment>> ListAsync(
        Guid offeringId, bool onlyActive, CancellationToken cancellationToken)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            $"SELECT {Columns} FROM TeachingAssignments WHERE OfferingId = $offering " +
            (onlyActive ? "AND RemovedBy = $none " : string.Empty) +
            "ORDER BY rowid;";
        command.Parameters.AddWithValue("$offering", SqliteStore.ToText(offeringId));
        command.Parameters.AddWithValue("$none", NoOne);

        var result = new List<TeachingAssignment>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            result.Add(Read(reader));
        }

        return result;
    }

    private static void Bind(SqliteCommand command, TeachingAssignment assignment)
    {
        command.Parameters.AddWithValue("$id", SqliteStore.ToText(assignment.Id));
        command.Parameters.AddWithValue("$offering", SqliteStore.ToText(assignment.OfferingId));
        command.Parameters.AddWithValue("$user", SqliteStore.ToText(assignment.UserId));
        command.Parameters.AddWithValue("$responsibility", (int)assignment.Responsibility);
        command.Parameters.AddWithValue("$removedBy", SqliteStore.ToText(assignment.RemovedBy));
        command.Parameters.AddWithValue("$removedAt", SqliteStore.ToText(assignment.RemovedAt));
    }

    private static TeachingAssignment Read(DbDataReader reader) =>
        new(
            Guid.Parse(reader.GetString(0)),
            Guid.Parse(reader.GetString(1)),
            Guid.Parse(reader.GetString(2)),
            (Responsibility)reader.GetInt32(3),
            Guid.Parse(reader.GetString(4)),
            SqliteStore.ParseDateTimeOffset(reader.GetString(5)));
}

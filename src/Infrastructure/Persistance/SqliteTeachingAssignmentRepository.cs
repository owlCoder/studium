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

    /// <summary>Atomično dodavanje: vraća false ako korisnik već ima aktivno angažovanje na izvođenju ili izvođenje ne postoji.</summary>
    public async Task<bool> TryAddAsync(
        TeachingAssignment assignment, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            $"INSERT OR IGNORE INTO TeachingAssignments ({Columns}) " +
            "SELECT $id, $offering, $user, $responsibility, $removedBy, $removedAt " +
            "WHERE EXISTS (SELECT 1 FROM CourseOfferings WHERE Id = $offering);";
        Bind(command, assignment);

        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    /// <summary>Vraća false ako angažovanje ili izvođenje ne postoji.</summary>
    public async Task<bool> UpdateAsync(
        TeachingAssignment assignment, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "UPDATE OR IGNORE TeachingAssignments SET OfferingId = $offering, UserId = $user, " +
            "Responsibility = $responsibility, RemovedBy = $removedBy, RemovedAt = $removedAt " +
            "WHERE Id = $id AND EXISTS (SELECT 1 FROM CourseOfferings WHERE Id = $offering);";
        Bind(command, assignment);

        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    /// <summary>
    /// Zamjena u jednoj transakciji: uklanjanje starog i upis novog odgovornog uspiju zajedno ili nijedno.
    /// Izlazak bez CommitAsync poništava sve, pa izvođenje ne može ostati bez odgovornog nastavnika.
    /// </summary>
    public async Task<bool> ReplaceAsync(
        TeachingAssignment removed, TeachingAssignment newResponsible, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        await using var remove = connection.CreateCommand();
        remove.Transaction = transaction;
        remove.CommandText =
            "UPDATE TeachingAssignments SET RemovedBy = $removedBy, RemovedAt = $removedAt " +
            "WHERE Id = $id AND RemovedBy = $none;";
        remove.Parameters.AddWithValue("$id", SqliteStore.ToText(removed.Id));
        remove.Parameters.AddWithValue("$removedBy", SqliteStore.ToText(removed.RemovedBy));
        remove.Parameters.AddWithValue("$removedAt", SqliteStore.ToText(removed.RemovedAt));
        remove.Parameters.AddWithValue("$none", NoOne);

        if (await remove.ExecuteNonQueryAsync(cancellationToken) != 1)
        {
            return false;
        }

        // Ako je novi odgovorni već na izvođenju, samo mu se mijenja uloga.
        await using var promote = connection.CreateCommand();
        promote.Transaction = transaction;
        promote.CommandText =
            "UPDATE TeachingAssignments SET Responsibility = $responsibility " +
            "WHERE Id = $id AND RemovedBy = $none;";
        promote.Parameters.AddWithValue("$id", SqliteStore.ToText(newResponsible.Id));
        promote.Parameters.AddWithValue("$responsibility", (int)newResponsible.Responsibility);
        promote.Parameters.AddWithValue("$none", NoOne);

        if (await promote.ExecuteNonQueryAsync(cancellationToken) == 0)
        {
            // Nije bio na izvođenju, pa se dodaje.
            await using var add = connection.CreateCommand();
            add.Transaction = transaction;
            add.CommandText =
                $"INSERT OR IGNORE INTO TeachingAssignments ({Columns}) " +
                "SELECT $id, $offering, $user, $responsibility, $removedBy, $removedAt " +
                "WHERE EXISTS (SELECT 1 FROM CourseOfferings WHERE Id = $offering);";
            Bind(add, newResponsible);

            if (await add.ExecuteNonQueryAsync(cancellationToken) != 1)
            {
                return false;
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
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

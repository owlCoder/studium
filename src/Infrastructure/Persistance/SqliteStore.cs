using System.Globalization;
using Microsoft.Data.Sqlite;
using Domain.Common;
using SQLitePCL;

namespace Infrastructure.Persistence;

public sealed class SqliteStore
{
    private readonly string _connectionString;

    static SqliteStore()
    {
        Batteries_V2.Init();
    }

    private SqliteStore(string databasePath)
    {
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Pooling = false,
            ForeignKeys = true
        }.ToString();
    }

    public static Result<SqliteStore> Create(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
        {
            return Result<SqliteStore>.Failure(
                "Putanja do baze mora biti zadata.");
        }

        if (databasePath.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
        {
            return Result<SqliteStore>.Failure(
                "Putanja do baze nije ispravna.");
        }

        var path = databasePath.Trim();

        if (!Path.IsPathFullyQualified(path))
        {
            if (Path.IsPathRooted(path))
            {
                return Result<SqliteStore>.Failure(
                    "Putanja do baze nije potpuna.");
            }

            path = Path.Combine(
                Directory.GetCurrentDirectory(), path);
        }

        var directory = Path.GetDirectoryName(path) ?? string.Empty;

        var directoryResult = SqliteDirectory.EnsureExists(directory);

        if (directoryResult.IsFailure)
        {
            return Result<SqliteStore>.Failure(directoryResult.Error);
        }

        var initialized = EnsureCreated(path);

        if (initialized.IsFailure)
        {
            return Result<SqliteStore>.Failure(initialized.Error);
        }

        return Result<SqliteStore>.Success(new SqliteStore(path));
    }

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();

        return connection;
    }

    public async Task<SqliteConnection> OpenAsync(
        CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        return connection;
    }

    private static Result EnsureCreated(string databasePath)
    {
        var openCode = raw.sqlite3_open(databasePath, out var opened);

        using var database = opened;

        if (openCode != raw.SQLITE_OK)
        {
            return Result.Failure(
                $"Baza nije dostupna. SQLite kod: {openCode}.");
        }

        raw.sqlite3_busy_timeout(database, 5000);

        var integrity = CheckIntegrity(database);

        if (integrity.IsFailure)
        {
            return integrity;
        }

        var schemaCode = raw.sqlite3_exec(
            database,
            "PRAGMA foreign_keys = ON; BEGIN IMMEDIATE; "
            + SqliteSchema.Sql
            + " COMMIT;");

        if (schemaCode != raw.SQLITE_OK)
        {
            return Result.Failure(
                $"Šema baze nije kreirana. SQLite kod: {schemaCode}.");
        }

        return Result.Success();
    }

    private static Result CheckIntegrity(sqlite3 database)
    {
        var code = raw.sqlite3_prepare_v2(
            database, "PRAGMA quick_check;", out var prepared);

        using var statement = prepared;

        if (code != raw.SQLITE_OK)
        {
            return Result.Failure(
                "Baza podataka je oštećena ili nedostupna.");
        }

        if (raw.sqlite3_step(statement) != raw.SQLITE_ROW)
        {
            return Result.Failure(
                "Provera integriteta baze nije uspela.");
        }

        var status = raw.sqlite3_column_text(statement, 0)
            .utf8_to_string();

        return status == "ok"
            ? Result.Success()
            : Result.Failure("Baza podataka je oštećena.");
    }

    internal static string ToText(DateTime value) =>
        value.ToString("O", CultureInfo.InvariantCulture);

    internal static string ToText(DateTimeOffset value) =>
        value.ToString("O", CultureInfo.InvariantCulture);

    internal static DateTime ParseDateTime(string text) =>
        DateTime.Parse(
            text,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);

    internal static DateTimeOffset ParseDateTimeOffset(string text) =>
        DateTimeOffset.Parse(
            text,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);

    internal static string ToText(Guid value) =>
        value.ToString("D", CultureInfo.InvariantCulture);
}

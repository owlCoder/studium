using System.Globalization;
using Microsoft.Data.Sqlite;
using Domain.Common;
namespace Infrastructure.Persistence;

/// <summary>
/// Trajno skladište (ST-004, ST-005): jedan SQLite fajl. Pri kreiranju pravi folder i tabele ako ne postoje,
/// pa podaci ostaju i posle ponovnog pokretanja. Svaka operacija otvara svoju vezu; pravila jedinstvenosti
/// čuva sama baza (UNIQUE), a ne samo kod, pa važe i za istovremene zahteve.
/// </summary>
public sealed class SqliteStore
{
    private readonly string _connectionString;

    private SqliteStore(string databasePath)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(databasePath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Pooling = false,
            ForeignKeys = true
        }.ToString();

        EnsureCreated();
    }

    /// <summary>Otvara (ili pravi) bazu. Prazna putanja je odbijena preko Result-a, bez izuzetka.</summary>
    public static Result<SqliteStore> Create(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
        {
            return Result<SqliteStore>.Failure("Putanja do baze mora biti zadata.");
        }

        return Result<SqliteStore>.Success(new SqliteStore(databasePath));
    }

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    public async Task<SqliteConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    private void EnsureCreated()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = SqliteSchema.Sql;
        command.ExecuteNonQuery();
    }

    // Vremena se čuvaju kao ISO-8601 tekst ("O"): redosled teksta je isti kao redosled vremena.
    internal static string ToText(DateTime value) => value.ToString("O", CultureInfo.InvariantCulture);

    internal static string ToText(DateTimeOffset value) => value.ToString("O", CultureInfo.InvariantCulture);

    internal static DateTime ParseDateTime(string text) =>
        DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

    internal static DateTimeOffset ParseDateTimeOffset(string text) =>
        DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

    // Id-jevi se uvek čuvaju kao tekst malim slovima, da poređenje u bazi bude pouzdano.
    internal static string ToText(Guid value) => value.ToString("D", CultureInfo.InvariantCulture);

    /// <summary>Povreda UNIQUE ili PRIMARY KEY ograničenja (duplikat). Ostale greške se ne guraju pod duplikat.</summary>
    internal static bool IsUniqueViolation(SqliteException exception) =>
        exception.SqliteErrorCode == 19 &&
        (exception.SqliteExtendedErrorCode is 2067 or 1555 ||
         exception.Message.Contains("UNIQUE constraint failed", StringComparison.Ordinal));
}

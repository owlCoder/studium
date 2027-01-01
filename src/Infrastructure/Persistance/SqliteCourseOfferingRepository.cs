using System.Data.Common;
using Application.Academic;
using Domain.Academic;
using Domain.Courses;
using Microsoft.Data.Sqlite;

namespace Infrastructure.Persistence;

/// <summary>
/// Trajno skladište izvođenja (ST-004). Implementira iste ugovore kao InMemoryCourseOfferingRepository:
/// ICourseOfferingRepository, ICourseOfferingLookup (ST-003), IOfferingStateReader (ST-006)
/// i IOfferingStatusReader (ST-007).
/// Par (predmet, godina) je jedinstven u samoj bazi, pa i dva istovremena zahteva daju samo jedno izvođenje.
/// </summary>
public sealed class SqliteCourseOfferingRepository
        : ICourseOfferingRepository, ICourseOfferingLookup, IOfferingStateReader, IOfferingStatusReader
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

    public async Task<IReadOnlyList<CourseOffering>> ListByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM CourseOfferings WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", SqliteStore.ToText(id));

        var offerings = new List<CourseOffering>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            if (Read(reader) is { } offering)
            {
                offerings.Add(offering);
            }
        }

        return offerings;
    }

    public async Task<IReadOnlyList<CourseOffering>> ListByYearAsync(Guid academicYearId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM CourseOfferings WHERE AcademicYearId = $year ORDER BY rowid;";
        command.Parameters.AddWithValue("$year", SqliteStore.ToText(academicYearId));

        var offerings = new List<CourseOffering>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            if (Read(reader) is { } offering)
            {
                offerings.Add(offering);
            }
        }

        return offerings;
    }

    public async Task<IReadOnlyList<CourseOffering>> ListByStateAsync(OfferingState state, bool includeArchived, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = includeArchived
            ? $"SELECT {Columns} FROM CourseOfferings WHERE State = $state ORDER BY rowid;"
            : $"SELECT {Columns} FROM CourseOfferings WHERE State = $state AND IsArchived = 0 ORDER BY rowid;";
        command.Parameters.AddWithValue("$state", (int)state);

        var offerings = new List<CourseOffering>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            if (Read(reader) is { } offering)
            {
                offerings.Add(offering);
            }
        }

        return offerings;
    }

    /// <summary>
    /// Upisuje izvođenje ako godina postoji i par (predmet, godina) je slobodan.
    /// Vraća false za duplikat ili nepostojeću godinu – bez izuzetka i bez try/catch.
    /// </summary>
    public async Task<bool> TryAddAsync(CourseOffering offering, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "INSERT OR IGNORE INTO CourseOfferings (Id, CourseId, AcademicYearId, State, IsArchived) " +
            "SELECT $id, $course, $year, $state, $archived " +
            "WHERE EXISTS (SELECT 1 FROM AcademicYears WHERE Id = $year);";
        command.Parameters.AddWithValue("$id", SqliteStore.ToText(offering.Id));
        command.Parameters.AddWithValue("$course", SqliteStore.ToText(offering.CourseId));
        command.Parameters.AddWithValue("$year", SqliteStore.ToText(offering.AcademicYearId));
        command.Parameters.AddWithValue("$state", (int)offering.State);
        command.Parameters.AddWithValue("$archived", offering.IsArchived ? 1 : 0);

        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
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

    // ST-006 i ostali: stanje izvođenja. Prazna lista ako izvođenje ne postoji (nikad null).
    public async Task<IReadOnlyList<OfferingState>> ListStateAsync(Guid offeringId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT State FROM CourseOfferings WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", SqliteStore.ToText(offeringId));

        var states = new List<OfferingState>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            states.Add((OfferingState)Convert.ToInt32(reader.GetValue(0)));
        }

        return states;
    }



    // ST-007 i ostali: stanje i arhiviranost traženih izvođenja.
    // Nepostojeća izvođenja se preskaču, pa je rezultat uvek lista (nikad null).
    // Oštećen red u bazi se preskače umesto da se baci izuzetak.
    public async Task<IReadOnlyList<OfferingStatus>> ListStatusesAsync(
        IReadOnlyCollection<Guid> offeringIds,
        CancellationToken cancellationToken = default)
    {
        var statuses = new List<OfferingStatus>();
        if (offeringIds.Count == 0)
        {
            return statuses;
        }

        await using var connection = await _store.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        // Za svaki traženi Id pravi se poseban parametar ($id0, $id1, ...), bez lepljenja vrednosti u SQL.
        var parameterNames = new List<string>();
        var index = 0;
        foreach (var requestedId in offeringIds)
        {
            var parameterName = "$id" + index;
            parameterNames.Add(parameterName);
            command.Parameters.AddWithValue(parameterName, SqliteStore.ToText(requestedId));
            index++;
        }

        command.CommandText =
            $"SELECT Id, State, IsArchived FROM CourseOfferings WHERE Id IN ({string.Join(", ", parameterNames)});";

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            if (!Guid.TryParse(reader.GetString(0), out var offeringId))
            {
                continue;
            }

            var state = (OfferingState)reader.GetInt32(1);
            if (!Enum.IsDefined(state))
            {
                continue;
            }

            statuses.Add(new OfferingStatus(offeringId, state, reader.GetInt32(2) == 1));
        }

        return statuses;
    }

    /// <summary>
    /// Domen nema javni konstruktor za postojeće stanje, pa se izvođenje vraća istim dozvoljenim prelazima
    /// kojima je i nastalo (U pripremi → Aktivno → Završeno → arhivirano). Domen ostaje nepromenjen.
    /// Oštećen zapis se ne vraća (null), umesto izuzetka. Baza ima ista pravila kao domen (CHECK ograničenja),
    /// pa se to u praksi ne dešava.
    /// </summary>
    private static CourseOffering? Read(DbDataReader reader)
    {
        var state = (OfferingState)reader.GetInt32(3);
        var archived = reader.GetInt32(4) == 1;

        var created = CourseOffering.Create(
            Guid.Parse(reader.GetString(0)),
            Guid.Parse(reader.GetString(1)),
            Guid.Parse(reader.GetString(2)));
        if (created.IsFailure)
        {
            return null;
        }

        var offering = created.Value!;

        if (state is OfferingState.Active or OfferingState.Completed
            && offering.ChangeState(OfferingState.Active).IsFailure)
        {
            return null;
        }

        if (state == OfferingState.Completed
            && offering.ChangeState(OfferingState.Completed).IsFailure)
        {
            return null;
        }

        if (archived && offering.Archive().IsFailure)
        {
            return null;
        }

        return offering;
    }
}

using Application.Academic;
using Domain.Academic;
using Infrastructure.Persistence;
using NUnit.Framework;

namespace Tests.Persistence;

/// <summary>
/// ST-004: ugovor IOfferingStatusReader (za ST-007) nad trajnim skladištem.
/// "Ponovno pokretanje" znači novi SqliteStore nad istim fajlom, bez podataka preostalih u memoriji.
/// </summary>
[TestFixture]
public sealed class SqliteOfferingStatusReaderTests
{
    private static readonly Guid ErsId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private string _path = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _path = Path.Combine(Path.GetTempPath(), $"studium-status-test-{Guid.NewGuid():N}.db");
    }

    [TearDown]
    public void TearDown()
    {
        if (File.Exists(_path))
        {
            File.Delete(_path);
        }
    }

    private SqliteStore Restart() => SqliteStore.Create(_path).Value!;

    // Izvođenje se upisuje u već postojeću godinu (strani ključ), kao u pravom toku.
    private static async Task<CourseOffering> SeedOfferingAsync(SqliteStore store)
    {
        var year = AcademicYear.Create(
            Guid.NewGuid(), "2026/2027", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30)).Value!;
        Assert.That(await new SqliteAcademicYearRepository(store).TryAddAsync(year), Is.True);

        var offering = CourseOffering.Create(Guid.NewGuid(), ErsId, year.Id).Value!;
        Assert.That(await new SqliteCourseOfferingRepository(store).TryAddAsync(offering), Is.True);
        return offering;
    }

    // ---------- pozitivni ----------

    [Test]
    public async Task ListStatuses_NewOffering_ReturnsInPreparationAndNotArchived()
    {
        var store = Restart();
        var offering = await SeedOfferingAsync(store);

        var statuses = await new SqliteCourseOfferingRepository(store).ListStatusesAsync(new[] { offering.Id });

        Assert.That(statuses, Has.Count.EqualTo(1));
        Assert.That(statuses[0].OfferingId, Is.EqualTo(offering.Id));
        Assert.That(statuses[0].State, Is.EqualTo(OfferingState.InPreparation));
        Assert.That(statuses[0].IsArchived, Is.False);
    }

    [Test]
    public async Task ListStatuses_ArchivedOffering_SurvivesRestart()
    {
        var store = Restart();
        var offering = await SeedOfferingAsync(store);
        offering.ChangeState(OfferingState.Active);
        offering.ChangeState(OfferingState.Completed);
        offering.Archive();
        Assert.That(await new SqliteCourseOfferingRepository(store).UpdateAsync(offering), Is.True);

        // Ponovno pokretanje: nova veza nad istim fajlom.
        var reader = new SqliteCourseOfferingRepository(Restart());
        var statuses = await reader.ListStatusesAsync(new[] { offering.Id });

        Assert.That(statuses, Has.Count.EqualTo(1));
        Assert.That(statuses[0].State, Is.EqualTo(OfferingState.Completed));
        Assert.That(statuses[0].IsArchived, Is.True);
    }

    // ---------- negativni i granični ----------

    [Test]
    public async Task ListStatuses_UnknownOffering_ReturnsEmptyListNotNull()
    {
        var reader = new SqliteCourseOfferingRepository(Restart());

        var statuses = await reader.ListStatusesAsync(new[] { Guid.NewGuid() });

        Assert.That(statuses, Is.Not.Null);
        Assert.That(statuses, Is.Empty);
    }

    [Test]
    public async Task ListStatuses_EmptyRequest_ReturnsEmptyList()
    {
        var store = Restart();
        await SeedOfferingAsync(store);

        var statuses = await new SqliteCourseOfferingRepository(store).ListStatusesAsync(Array.Empty<Guid>());

        Assert.That(statuses, Is.Empty);
    }

    [Test]
    public async Task ListStatuses_KnownAndUnknown_ReturnsOnlyKnown()
    {
        var store = Restart();
        var offering = await SeedOfferingAsync(store);

        var statuses = await new SqliteCourseOfferingRepository(store)
            .ListStatusesAsync(new[] { offering.Id, Guid.NewGuid() });

        Assert.That(statuses.Select(s => s.OfferingId), Is.EqualTo(new[] { offering.Id }));
    }
}

using Application.Academic;
using Application.Access;
using Domain.Academic;
using Infrastructure.Persistence;
using NUnit.Framework;

namespace Tests.Persistence;

/// <summary>ST-004: pretraga izvođenja po stanju nad trajno sačuvanim podacima.</summary>
[TestFixture]
public sealed class SqliteOfferingSearchByStateTests
{
    private static readonly UserContext Admin = new(Guid.NewGuid(), UserRole.Administrator);

    private string _path = null!;

    [SetUp]
    public void SetUp()
    {
        _path = Path.Combine(Path.GetTempPath(), $"studium-search-{Guid.NewGuid():N}.db");
    }

    [TearDown]
    public void TearDown()
    {
        try
        {
            if (File.Exists(_path))
            {
                File.Delete(_path);
            }
        }
        catch (IOException)
        {
            // Privremeni fajl; ako ga OS još drži, ne ruši test.
        }
    }

    // "Restart": novi SqliteStore nad istim fajlom.
    private SqliteStore Restart() => SqliteStore.Create(_path).Value!;

    private static AcademicYear NewYear()
    {
        var created = AcademicYear.Create(
            Guid.NewGuid(), "2026/2027", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30));
        Assert.That(created.IsSuccess, Is.True, created.Error);
        return created.Value!;
    }

    // Upisuje izvođenje u traženom stanju (po potrebi arhivirano) u bazu.
    private static async Task<CourseOffering> AddOfferingAsync(
        SqliteCourseOfferingRepository repository, Guid yearId, OfferingState state, bool archived = false)
    {
        var created = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), yearId);
        Assert.That(created.IsSuccess, Is.True, created.Error);
        var offering = created.Value!;
        Assert.That(await repository.TryAddAsync(offering), Is.True);

        if (state is OfferingState.Active or OfferingState.Completed)
        {
            Assert.That(offering.ChangeState(OfferingState.Active).IsSuccess, Is.True);
        }

        if (state == OfferingState.Completed)
        {
            Assert.That(offering.ChangeState(OfferingState.Completed).IsSuccess, Is.True);
        }

        if (archived)
        {
            Assert.That(offering.Archive().IsSuccess, Is.True);
        }

        Assert.That(await repository.UpdateAsync(offering), Is.True);
        return offering;
    }

    [Test]
    public async Task Search_AfterRestart_ReturnsOnlyOfferingsInChosenState()
    {
        var store = Restart();
        var year = NewYear();
        await new SqliteAcademicYearRepository(store).TryAddAsync(year);
        var offerings = new SqliteCourseOfferingRepository(store);
        await AddOfferingAsync(offerings, year.Id, OfferingState.InPreparation);
        var active = await AddOfferingAsync(offerings, year.Id, OfferingState.Active);
        await AddOfferingAsync(offerings, year.Id, OfferingState.Completed);

        // Ponovno pokretanje: ništa iz memorije, samo fajl.
        var handler = new SearchOfferingsByStateHandler(new SqliteCourseOfferingRepository(Restart()));
        var result = await handler.HandleAsync(
            new SearchOfferingsByStateQuery(Admin, OfferingState.Active, false));

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value!, Has.Count.EqualTo(1));
        Assert.That(result.Value![0].Id, Is.EqualTo(active.Id));
    }

    [Test]
    public async Task Search_AfterRestart_ArchivedAreExcludedByDefault_AndIncludedOnRequest()
    {
        var store = Restart();
        var year = NewYear();
        await new SqliteAcademicYearRepository(store).TryAddAsync(year);
        var offerings = new SqliteCourseOfferingRepository(store);
        await AddOfferingAsync(offerings, year.Id, OfferingState.Completed);
        await AddOfferingAsync(offerings, year.Id, OfferingState.Completed, archived: true);

        var handler = new SearchOfferingsByStateHandler(new SqliteCourseOfferingRepository(Restart()));
        var withoutArchived = await handler.HandleAsync(
            new SearchOfferingsByStateQuery(Admin, OfferingState.Completed, false));
        var withArchived = await handler.HandleAsync(
            new SearchOfferingsByStateQuery(Admin, OfferingState.Completed, true));

        Assert.That(withoutArchived.Value!, Has.Count.EqualTo(1));
        Assert.That(withoutArchived.Value!.Any(o => o.IsArchived), Is.False);
        Assert.That(withArchived.Value!, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task Search_NoOfferingsInState_ReturnsEmptyList()
    {
        var store = Restart();
        var year = NewYear();
        await new SqliteAcademicYearRepository(store).TryAddAsync(year);
        await AddOfferingAsync(new SqliteCourseOfferingRepository(store), year.Id, OfferingState.InPreparation);

        var handler = new SearchOfferingsByStateHandler(new SqliteCourseOfferingRepository(Restart()));
        var result = await handler.HandleAsync(
            new SearchOfferingsByStateQuery(Admin, OfferingState.Active, false));

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value, Is.Not.Null);
        Assert.That(result.Value!, Is.Empty);
    }
}

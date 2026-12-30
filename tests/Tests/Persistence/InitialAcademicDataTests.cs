using Application.Academic;
using Application.Access;
using Application.Staff;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;
using Infrastructure.Academic;
using Infrastructure.Demo;
using Infrastructure.Persistence;
using Infrastructure.Staff;
using NUnit.Framework;

namespace Tests.Persistence;

/// <summary>
/// ST-004 (tim 5): početni podaci nad SQLite bazom.
/// "Ponovno pokretanje" znači novi SqliteStore nad istim fajlom, bez podataka preostalih u memoriji.
/// Bez praznih vrednosti: stanje izvođenja se čita kao lista (IOfferingStatusReader), a korisnik kao lista (ListByIdAsync).
/// </summary>
[TestFixture]
public sealed class InitialAcademicDataTests
{
    private static readonly UserContext Admin = new(InitialAcademicData.AdminId, UserRole.Administrator);

    private string _path = string.Empty;

    // Repozitorijumi nad jednim otvaranjem baze.
    private sealed record Database(
        IAcademicYearRepository Years,
        ICourseOfferingRepository Offerings,
        IOfferingStatusReader Statuses,
        ITeachingAssignmentRepository Assignments);

    [SetUp]
    public void SetUp()
    {
        _path = Path.Combine(Path.GetTempPath(), $"studium-pocetni-test-{Guid.NewGuid():N}.db");
    }

    [TearDown]
    public void TearDown()
    {
        if (File.Exists(_path))
        {
            File.Delete(_path);
        }
    }

    // Svaki poziv otvara isti fajl iznova, kao posle ponovnog pokretanja.
    private Database Restart()
    {
        var opened = SqliteStore.Create(_path);
        Assert.That(opened.IsSuccess, Is.True, opened.Error);

        if (opened.Value is SqliteStore store)
        {
            var offerings = new SqliteCourseOfferingRepository(store);
            return new Database(
                new SqliteAcademicYearRepository(store),
                offerings,
                offerings,
                new SqliteTeachingAssignmentRepository(store));
        }

        // Ne dešava se posle uspešne provere iznad; tada se vraćaju prazna memorijska skladišta.
        var empty = new InMemoryCourseOfferingRepository();
        return new Database(
            new InMemoryAcademicYearRepository(),
            empty,
            empty,
            new InMemoryTeachingAssignmentRepository());
    }

    private static Task<Result<bool>> SeedAsync(Database db) =>
        InitialAcademicData.SeedAsync(db.Years, db.Offerings, db.Assignments);

    // ---------- pozitivni ----------

    [Test]
    public async Task Seed_EmptyDatabase_AddsYearOfferingsAndResponsibleTeacher()
    {
        var db = Restart();

        var seeded = await SeedAsync(db);

        Assert.That(seeded.IsSuccess, Is.True);
        Assert.That(seeded.Value, Is.True);

        var years = await db.Years.ListAsync();
        Assert.That(years.Select(y => y.Label), Is.EqualTo(new[] { InitialAcademicData.PreviousYearLabel }));

        var offerings = await db.Offerings.ListByYearAsync(InitialAcademicData.PreviousYearId);
        Assert.That(offerings, Has.Count.EqualTo(2));
        Assert.That(offerings.All(o => o.State == OfferingState.Completed), Is.True);

        foreach (var offering in offerings)
        {
            var active = await db.Assignments.ListActiveByOfferingAsync(offering.Id);
            Assert.That(active.Select(a => a.UserId), Is.EqualTo(new[] { InitialAcademicData.PetarId }));
            Assert.That(active.Select(a => a.Responsibility), Is.EqualTo(new[] { Responsibility.ResponsibleTeacher }));
        }
    }

    [Test]
    public async Task Seed_CalledAgainAfterRestart_DoesNotDuplicate()
    {
        await SeedAsync(Restart());

        var db = Restart();
        var second = await SeedAsync(db);

        Assert.That(second.IsSuccess, Is.True);
        Assert.That(second.Value, Is.False);
        Assert.That(await db.Years.ListAsync(), Has.Count.EqualTo(1));
        Assert.That(await db.Offerings.ListByYearAsync(InitialAcademicData.PreviousYearId), Has.Count.EqualTo(2));
        Assert.That(await db.Assignments.ListActiveByOfferingAsync(InitialAcademicData.ErsPreviousOfferingId),
            Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Seed_AfterRestart_KeepsArchivedAndCompletedStates()
    {
        await SeedAsync(Restart());

        var statuses = await Restart().Statuses.ListStatusesAsync(new[]
        {
            InitialAcademicData.ErsPreviousOfferingId,
            InitialAcademicData.OibPreviousOfferingId
        });

        Assert.That(statuses, Is.EquivalentTo(new[]
        {
            new OfferingStatus(InitialAcademicData.ErsPreviousOfferingId, OfferingState.Completed, true),
            new OfferingStatus(InitialAcademicData.OibPreviousOfferingId, OfferingState.Completed, false)
        }));
    }

    [Test]
    public async Task CreateUsers_ReturnsSameUsersOnEveryCall()
    {
        var first = await InitialAcademicData.CreateUsers().ListByIdAsync(InitialAcademicData.PetarId);
        var second = await InitialAcademicData.CreateUsers().ListByIdAsync(InitialAcademicData.PetarId);

        Assert.That(first, Is.EqualTo(second));
        Assert.That(first.Select(u => u.Role), Is.EqualTo(new[] { UserRole.Teacher }));
    }

    // ---------- negativni ----------

    [Test]
    public async Task Seed_WhenYearLabelAlreadyExists_DoesNotOverwriteExistingData()
    {
        var db = Restart();
        var existingId = Guid.NewGuid();
        var created = AcademicYear.Create(
            existingId, InitialAcademicData.PreviousYearLabel,
            new DateTime(2025, 9, 1), new DateTime(2026, 8, 31));
        Assert.That(created.Value is AcademicYear existing && await db.Years.TryAddAsync(existing), Is.True);

        var seeded = await SeedAsync(db);

        Assert.That(seeded.Value, Is.False);
        Assert.That((await db.Years.ListAsync()).Select(y => y.Id), Is.EqualTo(new[] { existingId }));
        Assert.That(await db.Statuses.ListStatusesAsync(new[] { InitialAcademicData.ErsPreviousOfferingId }),
            Is.Empty);
    }

    [Test]
    public async Task ChangeState_SeededArchivedOffering_IsRejected_AndStaysArchivedAfterRestart()
    {
        await SeedAsync(Restart());
        var handler = new ChangeOfferingStateHandler(Restart().Offerings);

        var result = await handler.HandleAsync(new ChangeOfferingStateCommand(
            Admin, InitialAcademicData.ErsPreviousOfferingId, OfferingState.Active));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("Arhivirano izvođenje"));

        var statuses = await Restart().Statuses.ListStatusesAsync(new[] { InitialAcademicData.ErsPreviousOfferingId });
        Assert.That(statuses, Is.EqualTo(new[]
        {
            new OfferingStatus(InitialAcademicData.ErsPreviousOfferingId, OfferingState.Completed, true)
        }));
    }

    [Test]
    public async Task AssignResponsible_OnSeededCompletedOffering_IsRejectedWithExplanation()
    {
        var db = Restart();
        await SeedAsync(db);
        var handler = new AssignResponsibleTeacherHandler(
            db.Statuses,
            db.Assignments,
            InitialAcademicData.CreateUsers());

        var result = await handler.HandleAsync(new AssignResponsibleTeacherCommand(
            Admin, InitialAcademicData.OibPreviousOfferingId, InitialAcademicData.MarkoId));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("završeno ili arhivirano"));
    }
}

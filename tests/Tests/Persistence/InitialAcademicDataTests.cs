using Application.Academic;
using Application.Access;
using Application.Staff;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;
using Infrastructure.Demo;
using Infrastructure.Persistence;
using NUnit.Framework;

namespace Tests.Persistence;

/// <summary>
/// ST-004 (tim 5): početni podaci nad SQLite bazom.
/// "Ponovno pokretanje" znači novi SqliteStore nad istim fajlom, bez podataka preostalih u memoriji.
/// </summary>
[TestFixture]
public sealed class InitialAcademicDataTests
{
    private static readonly UserContext Admin = new(InitialAcademicData.AdminId, UserRole.Administrator);

    private string _path = string.Empty;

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

    private SqliteStore Restart() => SqliteStore.Create(_path).Value!;

    private static Task<Result<bool>> SeedAsync(SqliteStore store) =>
        InitialAcademicData.SeedAsync(
            new SqliteAcademicYearRepository(store),
            new SqliteCourseOfferingRepository(store),
            new SqliteTeachingAssignmentRepository(store));

    // ---------- pozitivni ----------

    [Test]
    public async Task Seed_EmptyDatabase_AddsYearOfferingsAndResponsibleTeacher()
    {
        var store = Restart();

        var seeded = await SeedAsync(store);

        Assert.That(seeded.IsSuccess, Is.True);
        Assert.That(seeded.Value, Is.True);

        var years = await new SqliteAcademicYearRepository(store).ListAsync();
        Assert.That(years.Select(y => y.Label), Is.EqualTo(new[] { InitialAcademicData.PreviousYearLabel }));

        var offerings = await new SqliteCourseOfferingRepository(store)
            .ListByYearAsync(InitialAcademicData.PreviousYearId);
        Assert.That(offerings, Has.Count.EqualTo(2));
        Assert.That(offerings.All(o => o.State == OfferingState.Completed), Is.True);

        var assignments = new SqliteTeachingAssignmentRepository(store);
        foreach (var offering in offerings)
        {
            var active = await assignments.ListActiveByOfferingAsync(offering.Id);
            Assert.That(active, Has.Count.EqualTo(1));
            Assert.That(active[0].UserId, Is.EqualTo(InitialAcademicData.PetarId));
            Assert.That(active[0].Responsibility, Is.EqualTo(Responsibility.ResponsibleTeacher));
        }
    }

    [Test]
    public async Task Seed_CalledAgainAfterRestart_DoesNotDuplicate()
    {
        await SeedAsync(Restart());

        var store = Restart();
        var second = await SeedAsync(store);

        Assert.That(second.IsSuccess, Is.True);
        Assert.That(second.Value, Is.False);
        Assert.That(await new SqliteAcademicYearRepository(store).ListAsync(), Has.Count.EqualTo(1));
        Assert.That(await new SqliteCourseOfferingRepository(store)
            .ListByYearAsync(InitialAcademicData.PreviousYearId), Has.Count.EqualTo(2));
        Assert.That(await new SqliteTeachingAssignmentRepository(store)
            .ListActiveByOfferingAsync(InitialAcademicData.ErsPreviousOfferingId), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Seed_AfterRestart_KeepsArchivedAndCompletedStates()
    {
        await SeedAsync(Restart());

        var offerings = new SqliteCourseOfferingRepository(Restart());
        var ers = await offerings.GetByIdAsync(InitialAcademicData.ErsPreviousOfferingId);
        var oib = await offerings.GetByIdAsync(InitialAcademicData.OibPreviousOfferingId);

        Assert.That(ers!.State, Is.EqualTo(OfferingState.Completed));
        Assert.That(ers.IsArchived, Is.True);
        Assert.That(oib!.State, Is.EqualTo(OfferingState.Completed));
        Assert.That(oib.IsArchived, Is.False);
    }

    [Test]
    public async Task CreateUsers_ReturnsSameUsersOnEveryCall()
    {
        var first = await InitialAcademicData.CreateUsers().GetByIdAsync(InitialAcademicData.PetarId);
        var second = await InitialAcademicData.CreateUsers().GetByIdAsync(InitialAcademicData.PetarId);

        Assert.That(first, Is.EqualTo(second));
        Assert.That(first!.Role, Is.EqualTo(UserRole.Teacher));
    }

    // ---------- negativni ----------

    [Test]
    public async Task Seed_WhenYearLabelAlreadyExists_DoesNotOverwriteExistingData()
    {
        var store = Restart();
        var years = new SqliteAcademicYearRepository(store);
        var existing = AcademicYear.Create(
            Guid.NewGuid(), InitialAcademicData.PreviousYearLabel,
            new DateTime(2025, 9, 1), new DateTime(2026, 8, 31)).Value!;
        Assert.That(await years.TryAddAsync(existing), Is.True);

        var seeded = await SeedAsync(store);

        Assert.That(seeded.Value, Is.False);
        Assert.That((await years.ListAsync()).Single().Id, Is.EqualTo(existing.Id));
        Assert.That(await new SqliteCourseOfferingRepository(store)
            .GetByIdAsync(InitialAcademicData.ErsPreviousOfferingId), Is.Null);
    }

    [Test]
    public async Task ChangeState_SeededArchivedOffering_IsRejected_AndStaysArchivedAfterRestart()
    {
        await SeedAsync(Restart());
        var handler = new ChangeOfferingStateHandler(new SqliteCourseOfferingRepository(Restart()));

        var result = await handler.HandleAsync(new ChangeOfferingStateCommand(
            Admin, InitialAcademicData.ErsPreviousOfferingId, OfferingState.Active));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("Arhivirano izvođenje"));

        var ers = await new SqliteCourseOfferingRepository(Restart())
            .GetByIdAsync(InitialAcademicData.ErsPreviousOfferingId);
        Assert.That(ers!.State, Is.EqualTo(OfferingState.Completed));
        Assert.That(ers.IsArchived, Is.True);
    }

    [Test]
    public async Task AssignResponsible_OnSeededCompletedOffering_IsRejectedWithExplanation()
    {
        var store = Restart();
        await SeedAsync(store);
        var handler = new AssignResponsibleTeacherHandler(
            new SqliteCourseOfferingRepository(store),
            new SqliteTeachingAssignmentRepository(store),
            InitialAcademicData.CreateUsers());

        var result = await handler.HandleAsync(new AssignResponsibleTeacherCommand(
            Admin, InitialAcademicData.OibPreviousOfferingId, InitialAcademicData.MarkoId));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("završeno ili arhivirano"));
    }
}

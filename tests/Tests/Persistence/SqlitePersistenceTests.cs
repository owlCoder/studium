using Domain.Academic;
using Domain.Staff;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using NUnit.Framework;

namespace Tests.Persistence;

/// <summary>
/// ST-004 / ST-005: trajno čuvanje. "Ponovno pokretanje" znači novi SqliteStore i novi repozitorijumi
/// nad istim fajlom, bez ikakvog podatka preostalog u memoriji. Podaci u testovima su sintetički.
/// </summary>
[TestFixture]
public class SqlitePersistenceTests
{
    private static readonly Guid ErsId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OtherCourseId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private string _path = null!;

    [SetUp]
    public void SetUp()
    {
        _path = Path.Combine(Path.GetTempPath(), $"studium-test-{Guid.NewGuid():N}.db");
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

    // "Ponovno pokretanje sistema": nova veza nad istim fajlom.
    private SqliteStore Restart() => SqliteStore.Create(_path).Value!;
    private static AcademicYear NewYear(string label = "2026/2027", int startYear = 2026)
    {
        var created = AcademicYear.Create(
            Guid.NewGuid(), label, new DateTime(startYear, 10, 1), new DateTime(startYear + 1, 9, 30));
        Assert.That(created.IsSuccess, Is.True, created.Error);
        return created.Value!;
    }

    private static CourseOffering NewOffering(Guid courseId, Guid yearId)
    {
        var created = CourseOffering.Create(Guid.NewGuid(), courseId, yearId);
        Assert.That(created.IsSuccess, Is.True, created.Error);
        return created.Value!;
    }

    // Izvođenje se upisuje u već postojeću godinu (strani ključ), kao u pravom toku.
    private static async Task<CourseOffering> SeedOfferingAsync(SqliteStore store, string yearLabel = "2026/2027")
    {
        var year = NewYear(yearLabel);
        Assert.That(await new SqliteAcademicYearRepository(store).TryAddAsync(year), Is.True);

        var offering = NewOffering(ErsId, year.Id);
        Assert.That(await new SqliteCourseOfferingRepository(store).TryAddAsync(offering), Is.True);
        return offering;
    }

    private static TeachingAssignment NewAssignment(Guid offeringId, Guid userId, Responsibility responsibility) =>
        new(Guid.NewGuid(), offeringId, userId, responsibility);

    // ---------- Akademske godine ----------

    [Test]
    public async Task Year_AfterRestart_IsStillThere()
    {
        var year = NewYear();
        Assert.That(await new SqliteAcademicYearRepository(Restart()).TryAddAsync(year), Is.True);

        var result = await new SqliteAcademicYearRepository(Restart())
            .ListByIdAsync(year.Id);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value, Has.Count.EqualTo(1));

        var loaded = result.Value![0];

        Assert.That(loaded, Is.Not.Null);
        Assert.That(loaded!.Label, Is.EqualTo("2026/2027"));
        Assert.That(loaded.StartsAt, Is.EqualTo(year.StartsAt));
        Assert.That(loaded.EndsAt, Is.EqualTo(year.EndsAt));
    }

    [Test]
    public async Task Year_DuplicateLabel_DifferentCase_IsRejected_AndOnlyOneIsKept()
    {
        var repository = new SqliteAcademicYearRepository(Restart());
        Assert.That(await repository.TryAddAsync(NewYear("AB-2026")), Is.True);

        var duplicate = await repository.TryAddAsync(NewYear("ab-2026"));

        Assert.That(duplicate, Is.False);
        var years = await new SqliteAcademicYearRepository(Restart()).ListAsync();
        Assert.That(years.Count, Is.EqualTo(1));
        Assert.That(years[0].Label, Is.EqualTo("AB-2026"));
    }

    [Test]
    public async Task Year_ExistsByLabel_IgnoresCaseAndSpaces_AfterRestart()
    {
        await new SqliteAcademicYearRepository(Restart()).TryAddAsync(NewYear("AB-2026"));

        var repository = new SqliteAcademicYearRepository(Restart());

        Assert.That(await repository.ExistsByLabelAsync("  ab-2026 "), Is.True);
        Assert.That(await repository.ExistsByLabelAsync("AB-2099"), Is.False);
    }

    [Test]
    public async Task Year_Update_SurvivesRestart_AndKeepsId()
    {
        var year = NewYear("2026/2027");
        await new SqliteAcademicYearRepository(Restart()).TryAddAsync(year);

        var changed = AcademicYear.Create(year.Id, "2026/27", new DateTime(2026, 10, 5), new DateTime(2027, 9, 25));
        Assert.That(changed.IsSuccess, Is.True, changed.Error);
        Assert.That(await new SqliteAcademicYearRepository(Restart()).TryUpdateAsync(changed.Value!), Is.True);

        var years = await new SqliteAcademicYearRepository(Restart()).ListAsync();
        Assert.That(years.Count, Is.EqualTo(1));
        Assert.That(years[0].Id, Is.EqualTo(year.Id));
        Assert.That(years[0].Label, Is.EqualTo("2026/27"));
        Assert.That(years[0].StartsAt, Is.EqualTo(new DateTime(2026, 10, 5)));
    }

    [Test]
    public async Task Year_Update_ToLabelOfAnotherYear_IsRejected_AndNothingChanges()
    {
        var first = NewYear("2026/2027", 2026);
        var second = NewYear("2027/2028", 2027);
        var repository = new SqliteAcademicYearRepository(Restart());
        await repository.TryAddAsync(first);
        await repository.TryAddAsync(second);

        var clash = AcademicYear.Create(second.Id, "2026/2027", second.StartsAt, second.EndsAt);
        Assert.That(clash.IsSuccess, Is.True, clash.Error);

        Assert.That(await repository.TryUpdateAsync(clash.Value!), Is.False);

        var result = await new SqliteAcademicYearRepository(Restart())
            .ListByIdAsync(second.Id);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value, Has.Count.EqualTo(1));

        var loaded = result.Value![0];
        Assert.That(loaded!.Label, Is.EqualTo("2027/2028"));
    }

    [Test]
    public async Task Year_Update_UnknownYear_ReturnsFalse_AndSavesNothing()
    {
        var repository = new SqliteAcademicYearRepository(Restart());

        Assert.That(await repository.TryUpdateAsync(NewYear()), Is.False);

        Assert.That((await repository.ListAsync()).Count, Is.EqualTo(0));
    }

    [Test]
    public async Task Year_List_IsSortedByStart()
    {
        var repository = new SqliteAcademicYearRepository(Restart());
        await repository.TryAddAsync(NewYear("2028/2029", 2028));
        await repository.TryAddAsync(NewYear("2026/2027", 2026));
        await repository.TryAddAsync(NewYear("2027/2028", 2027));

        var years = await new SqliteAcademicYearRepository(Restart()).ListAsync();

        Assert.That(years.Select(y => y.Label).ToArray(),
            Is.EqualTo(new[] { "2026/2027", "2027/2028", "2028/2029" }));
    }

    [Test]
    public async Task Year_ListById_UnknownId_ReturnsEmptyList()
    {
        var result = await new SqliteAcademicYearRepository(Restart())
            .ListByIdAsync(Guid.NewGuid());

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value, Is.Empty);
    }

    [Test]
    public async Task Year_ConcurrentSameLabel_OnlyOneIsSaved()
    {
        var store = Restart();

        var attempts = Enumerable.Range(0, 8)
            .Select(_ => Task.Run(() => new SqliteAcademicYearRepository(store).TryAddAsync(NewYear("2026/2027"))))
            .ToArray();
        var results = await Task.WhenAll(attempts);

        Assert.That(results.Count(saved => saved), Is.EqualTo(1));
        Assert.That((await new SqliteAcademicYearRepository(Restart()).ListAsync()).Count, Is.EqualTo(1));
    }

    // ---------- Izvođenja ----------

    [Test]
    public async Task Offering_AfterRestart_KeepsStateAndArchive()
    {
        var store = Restart();
        var offering = await SeedOfferingAsync(store);
        var repository = new SqliteCourseOfferingRepository(store);

        Assert.That(offering.ChangeState(OfferingState.Active).IsSuccess, Is.True);
        Assert.That(await repository.UpdateAsync(offering), Is.True);

        var afterActive = new SqliteCourseOfferingRepository(Restart());
        Assert.That(await afterActive.GetStateAsync(offering.Id), Is.EqualTo(OfferingState.Active));
        Assert.That(afterActive.HasActiveOfferings(ErsId), Is.True);

        Assert.That(offering.ChangeState(OfferingState.Completed).IsSuccess, Is.True);
        Assert.That(offering.Archive().IsSuccess, Is.True);
        Assert.That(await afterActive.UpdateAsync(offering), Is.True);

        var afterArchive = new SqliteCourseOfferingRepository(Restart());
        var loaded = await afterArchive.GetByIdAsync(offering.Id);
        Assert.That(loaded, Is.Not.Null);
        Assert.That(loaded!.State, Is.EqualTo(OfferingState.Completed));
        Assert.That(loaded.IsArchived, Is.True);
        Assert.That(afterArchive.HasActiveOfferings(ErsId), Is.False);
    }

    [Test]
    public async Task Offering_NewOffering_IsInPreparation_AfterRestart()
    {
        var offering = await SeedOfferingAsync(Restart());

        var loaded = await new SqliteCourseOfferingRepository(Restart()).GetByIdAsync(offering.Id);

        Assert.That(loaded!.State, Is.EqualTo(OfferingState.InPreparation));
        Assert.That(loaded.IsArchived, Is.False);
        Assert.That(loaded.CourseId, Is.EqualTo(ErsId));
        Assert.That(loaded.AcademicYearId, Is.EqualTo(offering.AcademicYearId));
    }

    [Test]
    public async Task Offering_DuplicatePair_IsRejected_EvenAfterRestart()
    {
        var original = await SeedOfferingAsync(Restart());

        var repository = new SqliteCourseOfferingRepository(Restart());
        var duplicate = NewOffering(original.CourseId, original.AcademicYearId);

        Assert.That(await repository.TryAddAsync(duplicate), Is.False);
        Assert.That(await repository.GetByIdAsync(duplicate.Id), Is.Null);
        Assert.That(await repository.ExistsAsync(original.CourseId, original.AcademicYearId), Is.True);
    }

    [Test]
    public async Task Offering_SameCourse_OtherYear_AndOtherCourse_SameYear_AreAllowed()
    {
        var store = Restart();
        var first = await SeedOfferingAsync(store, "2026/2027");
        var secondYear = NewYear("2027/2028", 2027);
        await new SqliteAcademicYearRepository(store).TryAddAsync(secondYear);
        var repository = new SqliteCourseOfferingRepository(store);

        Assert.That(await repository.TryAddAsync(NewOffering(ErsId, secondYear.Id)), Is.True);
        Assert.That(await repository.TryAddAsync(NewOffering(OtherCourseId, first.AcademicYearId)), Is.True);
    }

    [Test]
    public async Task Offering_UnknownYear_ReturnsFalse_AndNothingIsSaved()
    {
        var repository = new SqliteCourseOfferingRepository(Restart());
        var orphan = NewOffering(ErsId, Guid.NewGuid());

        Assert.That(await repository.TryAddAsync(orphan), Is.False);

        Assert.That(await repository.GetByIdAsync(orphan.Id), Is.Null);
    }

    [Test]
    public async Task Offering_Update_UnknownOffering_ReturnsFalse()
    {
        var repository = new SqliteCourseOfferingRepository(Restart());

        Assert.That(await repository.UpdateAsync(NewOffering(ErsId, Guid.NewGuid())), Is.False);
    }

    [Test]
    public async Task Offering_UnknownId_HasNoStateAndNoRow()
    {
        var repository = new SqliteCourseOfferingRepository(Restart());

        Assert.That(await repository.GetStateAsync(Guid.NewGuid()), Is.Null);
        Assert.That(await repository.GetByIdAsync(Guid.NewGuid()), Is.Null);
        Assert.That(repository.HasActiveOfferings(ErsId), Is.False);
    }

    [Test]
    public async Task Offering_ConcurrentSamePair_OnlyOneIsSaved()
    {
        var store = Restart();
        var year = NewYear();
        await new SqliteAcademicYearRepository(store).TryAddAsync(year);

        var attempts = Enumerable.Range(0, 8)
            .Select(_ => Task.Run(() =>
                new SqliteCourseOfferingRepository(store).TryAddAsync(NewOffering(ErsId, year.Id))))
            .ToArray();
        var results = await Task.WhenAll(attempts);

        Assert.That(results.Count(saved => saved), Is.EqualTo(1));
    }

    // ---------- Nastavnici i saradnici ----------

    [Test]
    public async Task Assignments_AfterRestart_AreStillThere()
    {
        var store = Restart();
        var offering = await SeedOfferingAsync(store);
        var teacherId = Guid.NewGuid();
        var assistantId = Guid.NewGuid();
        var repository = new SqliteTeachingAssignmentRepository(store);

        Assert.That(await repository.TryAddAsync(
            NewAssignment(offering.Id, teacherId, Responsibility.ResponsibleTeacher)), Is.True);
        Assert.That(await repository.TryAddAsync(
            NewAssignment(offering.Id, assistantId, Responsibility.Assistant)), Is.True);

        var restarted = new SqliteTeachingAssignmentRepository(Restart());
        var active = await restarted.ListActiveByOfferingAsync(offering.Id);
        var teacher = await restarted.GetActiveAsync(offering.Id, teacherId);

        Assert.That(active.Count, Is.EqualTo(2));
        Assert.That(teacher, Is.Not.Null);
        Assert.That(teacher!.Responsibility, Is.EqualTo(Responsibility.ResponsibleTeacher));
        Assert.That(teacher.IsActive, Is.True);
    }

    [Test]
    public async Task Assignment_DuplicateActive_IsRejected_AndOnlyOneRowKept()
    {
        var store = Restart();
        var offering = await SeedOfferingAsync(store);
        var userId = Guid.NewGuid();
        var repository = new SqliteTeachingAssignmentRepository(store);
        await repository.TryAddAsync(NewAssignment(offering.Id, userId, Responsibility.Assistant));

        var again = await repository.TryAddAsync(NewAssignment(offering.Id, userId, Responsibility.Teacher));

        Assert.That(again, Is.False);
        var all = await new SqliteTeachingAssignmentRepository(Restart()).ListAllByOfferingAsync(offering.Id);
        Assert.That(all.Count, Is.EqualTo(1));
        Assert.That(all[0].Responsibility, Is.EqualTo(Responsibility.Assistant));
    }

    [Test]
    public async Task Assignment_Removed_KeepsRow_AndAuthorship_AndAllowsReAdd()
    {
        var store = Restart();
        var offering = await SeedOfferingAsync(store);
        var userId = Guid.NewGuid();
        var removerId = Guid.NewGuid();
        var original = NewAssignment(offering.Id, userId, Responsibility.Assistant);
        var repository = new SqliteTeachingAssignmentRepository(store);
        await repository.TryAddAsync(original);

        var removed = new TeachingAssignment(
            original.Id, original.OfferingId, original.UserId, original.Responsibility, removerId, Now);
        Assert.That(await repository.UpdateAsync(removed), Is.True);

        var restarted = new SqliteTeachingAssignmentRepository(Restart());
        Assert.That(await restarted.GetActiveAsync(offering.Id, userId), Is.Null);
        Assert.That((await restarted.ListActiveByOfferingAsync(offering.Id)).Count, Is.EqualTo(0));

        var all = await restarted.ListAllByOfferingAsync(offering.Id);
        Assert.That(all.Count, Is.EqualTo(1));
        Assert.That(all[0].RemovedBy, Is.EqualTo(removerId));
        Assert.That(all[0].RemovedAt, Is.EqualTo(Now));
        Assert.That(all[0].IsActive, Is.False);

        Assert.That(await restarted.TryAddAsync(
            NewAssignment(offering.Id, userId, Responsibility.Teacher)), Is.True);
        Assert.That((await restarted.ListAllByOfferingAsync(offering.Id)).Count, Is.EqualTo(2));
        Assert.That((await restarted.ListActiveByOfferingAsync(offering.Id)).Count, Is.EqualTo(1));
    }

    [Test]
    public async Task Assignment_UnknownOffering_ReturnsFalse()
    {
        var repository = new SqliteTeachingAssignmentRepository(Restart());
        var orphan = NewAssignment(Guid.NewGuid(), Guid.NewGuid(), Responsibility.Teacher);

        Assert.That(await repository.TryAddAsync(orphan), Is.False);

        Assert.That(await repository.GetActiveAsync(orphan.OfferingId, orphan.UserId), Is.Null);
    }

    [Test]
    public async Task Assignment_Update_UnknownAssignment_ReturnsFalse()
    {
        var store = Restart();
        var offering = await SeedOfferingAsync(store);
        var repository = new SqliteTeachingAssignmentRepository(store);

        Assert.That(await repository.UpdateAsync(
            NewAssignment(offering.Id, Guid.NewGuid(), Responsibility.Assistant)), Is.False);
    }

    [Test]
    public async Task Assignment_ConcurrentSameUser_OnlyOneIsSaved()
    {
        var store = Restart();
        var offering = await SeedOfferingAsync(store);
        var userId = Guid.NewGuid();

        var attempts = Enumerable.Range(0, 8)
            .Select(_ => Task.Run(() => new SqliteTeachingAssignmentRepository(store)
                .TryAddAsync(NewAssignment(offering.Id, userId, Responsibility.Assistant))))
            .ToArray();
        var results = await Task.WhenAll(attempts);

        Assert.That(results.Count(saved => saved), Is.EqualTo(1));
    }


    [Test]
    public async Task Assignment_Replace_SurvivesRestart_AndKeepsOldRecord()
    {
        var offering = await SeedOfferingAsync(Restart());
        var admin = Guid.NewGuid();
        var petar = NewAssignment(offering.Id, Guid.NewGuid(), Responsibility.ResponsibleTeacher);
        var ana = NewAssignment(offering.Id, Guid.NewGuid(), Responsibility.ResponsibleTeacher);
        await new SqliteTeachingAssignmentRepository(Restart()).TryAddAsync(petar);

        var replaced = await new SqliteTeachingAssignmentRepository(Restart())
            .ReplaceAsync(RemovedCopy(petar, admin), ana);

        Assert.That(replaced, Is.True);
        var repository = new SqliteTeachingAssignmentRepository(Restart());
        var active = await repository.ListActiveByOfferingAsync(offering.Id);
        Assert.That(active.Select(a => a.UserId).ToArray(), Is.EqualTo(new[] { ana.UserId }));

        var all = await repository.ListAllByOfferingAsync(offering.Id);
        var oldRecord = all.Single(a => a.Id == petar.Id);
        Assert.That(all.Count, Is.EqualTo(2));
        Assert.That(oldRecord.RemovedBy, Is.EqualTo(admin));
        Assert.That(oldRecord.RemovedAt, Is.EqualTo(Now));
    }

    [Test]
    public async Task Assignment_Replace_WhenNewUserAlreadyAssigned_KeepsOldResponsible()
    {
        var offering = await SeedOfferingAsync(Restart());
        var petar = NewAssignment(offering.Id, Guid.NewGuid(), Responsibility.ResponsibleTeacher);
        var ana = NewAssignment(offering.Id, Guid.NewGuid(), Responsibility.Teacher);
        var repository = new SqliteTeachingAssignmentRepository(Restart());
        await repository.TryAddAsync(petar);
        await repository.TryAddAsync(ana);

        var anaAgain = NewAssignment(offering.Id, ana.UserId, Responsibility.ResponsibleTeacher);
        var replaced = await repository.ReplaceAsync(RemovedCopy(petar, Guid.NewGuid()), anaAgain);

        // Uklanjanje Petra je već bilo izvršeno u transakciji, pa ovo dokazuje da je poništeno.
        Assert.That(replaced, Is.False);
        var stillActive = await new SqliteTeachingAssignmentRepository(Restart())
            .GetActiveAsync(offering.Id, petar.UserId);
        Assert.That(stillActive, Is.Not.Null);
    }

    [Test]
    public async Task Assignment_Replace_WhenOldAlreadyRemoved_ReturnsFalse_AndAddsNothing()
    {
        var offering = await SeedOfferingAsync(Restart());
        var petar = NewAssignment(offering.Id, Guid.NewGuid(), Responsibility.ResponsibleTeacher);
        var ana = NewAssignment(offering.Id, Guid.NewGuid(), Responsibility.ResponsibleTeacher);
        var marko = NewAssignment(offering.Id, Guid.NewGuid(), Responsibility.ResponsibleTeacher);
        var repository = new SqliteTeachingAssignmentRepository(Restart());
        await repository.TryAddAsync(petar);
        var removed = RemovedCopy(petar, Guid.NewGuid());

        Assert.That(await repository.ReplaceAsync(removed, ana), Is.True);
        Assert.That(await repository.ReplaceAsync(removed, marko), Is.False);

        var active = await repository.ListActiveByOfferingAsync(offering.Id);
        Assert.That(active.Select(a => a.UserId).ToArray(), Is.EqualTo(new[] { ana.UserId }));
    }


    [Test]
    public async Task Assignment_Replace_PromotesExistingTeacher_AfterRestart()
    {
        var offering = await SeedOfferingAsync(Restart());
        var petar = NewAssignment(offering.Id, Guid.NewGuid(), Responsibility.ResponsibleTeacher);
        var ana = NewAssignment(offering.Id, Guid.NewGuid(), Responsibility.Teacher);
        var repository = new SqliteTeachingAssignmentRepository(Restart());
        await repository.TryAddAsync(petar);
        await repository.TryAddAsync(ana);

        var promoted = new TeachingAssignment(
            ana.Id, ana.OfferingId, ana.UserId, Responsibility.ResponsibleTeacher);
        Assert.That(await repository.ReplaceAsync(RemovedCopy(petar, Guid.NewGuid()), promoted), Is.True);

        var active = await new SqliteTeachingAssignmentRepository(Restart())
            .ListActiveByOfferingAsync(offering.Id);
        Assert.That(active.Count, Is.EqualTo(1));
        Assert.That(active[0].Id, Is.EqualTo(ana.Id));
        Assert.That(active[0].Responsibility, Is.EqualTo(Responsibility.ResponsibleTeacher));
    }

    private static TeachingAssignment RemovedCopy(TeachingAssignment assignment, Guid removedBy) =>
        new(assignment.Id, assignment.OfferingId, assignment.UserId, assignment.Responsibility, removedBy, Now);
}

using Application.Academic;
using Domain.Academic;
using Domain.Courses;
using Infrastructure.Academic;
using Infrastructure.Courses;
using NUnit.Framework;

namespace Tests.Academic;

/// <summary>
/// ST-004: testovi poslovnih pravila za akademske godine i izvođenja predmeta.
/// Dopunjuju CourseOfferingTests i AcademicYearsHandlersTests (ne menjaju ih).
/// </summary>
[TestFixture]
public sealed class AcademicRulesTests
{
    private static readonly Guid ErsId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OibId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private Course _ers = null!;
    private Course _oib = null!;
    private InMemoryAcademicYearRepository _years = null!;
    private InMemoryCourseOfferingRepository _offerings = null!;
    private CreateAcademicYearHandler _createYear = null!;
    private CreateCourseOfferingHandler _createOffering = null!;

    [SetUp]
    public void SetUp()
    {
        _ers = new Course(ErsId, "ERS", "Elementi razvoja softvera");
        _oib = new Course(OibId, "OIB", "Osnove informacione bezbednosti");

        // Isti objekti Course se dele sa readerom, pa promena IsActive u testu važi i za handler.
        var courses = new InMemoryCourseReader(new[] { _ers, _oib });

        _years = new InMemoryAcademicYearRepository();
        _offerings = new InMemoryCourseOfferingRepository();
        _createYear = new CreateAcademicYearHandler(_years);
        _createOffering = new CreateCourseOfferingHandler(_offerings, _years, courses);
    }

    private Task<Guid> CreateYear(string label, int startYear) =>
        _createYear.HandleAsync(new CreateAcademicYearCommand(
            label,
            new DateTime(startYear, 10, 1),
            new DateTime(startYear + 1, 9, 30)));

    // ---------- 1) Početak godine mora prethoditi kraju ----------

    [Test]
    public void AcademicYear_StartEqualsEnd_IsRejected()
    {
        var day = new DateTime(2026, 10, 1);

        Assert.Throws<ArgumentException>(() =>
            new AcademicYear(Guid.NewGuid(), "2026/2027", day, day));
    }

    [Test]
    public void AcademicYear_StartOneDayBeforeEnd_IsAccepted()
    {
        Assert.DoesNotThrow(() =>
            new AcademicYear(Guid.NewGuid(), "2026/2027",
                new DateTime(2026, 10, 1), new DateTime(2026, 10, 2)));
    }

    [Test]
    public void CreateYear_StartAfterEnd_IsRejected_AndNothingIsSaved()
    {
        Assert.ThrowsAsync<ArgumentException>(async () =>
            await _createYear.HandleAsync(new CreateAcademicYearCommand(
                "2026/2027", new DateTime(2027, 9, 30), new DateTime(2026, 10, 1))));

        Assert.That(_years.ListAsync().Result, Is.Empty);
    }

    [TestCase("")]
    [TestCase("   ")]
    public void CreateYear_EmptyOrWhitespaceLabel_IsRejected(string label)
    {
        Assert.ThrowsAsync<ArgumentException>(async () =>
            await _createYear.HandleAsync(new CreateAcademicYearCommand(
                label, new DateTime(2026, 10, 1), new DateTime(2027, 9, 30))));
    }

    [TestCase("  2026/2027  ")]
    [TestCase("2026/2027\t")]
    public async Task CreateYear_LabelDiffersOnlyByWhitespace_IsRejectedAsDuplicate(string label)
    {
        await CreateYear("2026/2027", 2026);

        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _createYear.HandleAsync(new CreateAcademicYearCommand(
                label, new DateTime(2026, 10, 1), new DateTime(2027, 9, 30))));
    }

    [Test]
    public async Task CreateYear_LabelDiffersOnlyByCase_IsRejectedAsDuplicate()
    {
        await _createYear.HandleAsync(new CreateAcademicYearCommand(
            "AY-2026", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30)));

        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _createYear.HandleAsync(new CreateAcademicYearCommand(
                "ay-2026", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30))));
    }

    // ---------- 2) Isti predmet u istoj godini se odbija ----------

    [Test]
    public async Task CreateOffering_SameCourseSameYear_IsRejected_AndOnlyOneRemains()
    {
        var yearId = await CreateYear("2026/2027", 2026);
        var firstId = await _createOffering.HandleAsync(new CreateCourseOfferingCommand(ErsId, yearId));

        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _createOffering.HandleAsync(new CreateCourseOfferingCommand(ErsId, yearId)));

        var first = await _offerings.GetByIdAsync(firstId);
        Assert.That(first, Is.Not.Null);
        Assert.That(first!.State, Is.EqualTo(OfferingState.InPreparation));
    }

    [Test]
    public async Task CreateOffering_DifferentCourseSameYear_Succeeds()
    {
        var yearId = await CreateYear("2026/2027", 2026);

        await _createOffering.HandleAsync(new CreateCourseOfferingCommand(ErsId, yearId));
        var second = await _createOffering.HandleAsync(new CreateCourseOfferingCommand(OibId, yearId));

        Assert.That(second, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public async Task CreateOffering_SameCourseTwoYears_YieldsTwoSeparateOfferings()
    {
        var y1 = await CreateYear("2026/2027", 2026);
        var y2 = await CreateYear("2027/2028", 2027);

        var id1 = await _createOffering.HandleAsync(new CreateCourseOfferingCommand(ErsId, y1));
        var id2 = await _createOffering.HandleAsync(new CreateCourseOfferingCommand(ErsId, y2));

        Assert.That(id1, Is.Not.EqualTo(id2));
        Assert.That(await _offerings.ExistsAsync(ErsId, y1), Is.True);
        Assert.That(await _offerings.ExistsAsync(ErsId, y2), Is.True);
    }

    // ---------- 3) Neaktivan predmet ne dozvoljava izvođenje ----------

    [Test]
    public async Task CreateOffering_InactiveCourse_IsRejected_AndNothingIsSaved()
    {
        var yearId = await CreateYear("2026/2027", 2026);
        _ers.IsActive = false;

        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _createOffering.HandleAsync(new CreateCourseOfferingCommand(ErsId, yearId)));

        Assert.That(await _offerings.ExistsAsync(ErsId, yearId), Is.False);
    }

    [Test]
    public async Task DeactivatingCourse_KeepsExistingOffering_ButBlocksNewOne()
    {
        var y1 = await CreateYear("2026/2027", 2026);
        var y2 = await CreateYear("2027/2028", 2027);
        var existingId = await _createOffering.HandleAsync(new CreateCourseOfferingCommand(ErsId, y1));

        _ers.IsActive = false;

        // Postojeće izvođenje ostaje dostupno...
        Assert.That(await _offerings.GetByIdAsync(existingId), Is.Not.Null);

        // ...a novo za istu (deaktiviranu) šifru se odbija.
        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _createOffering.HandleAsync(new CreateCourseOfferingCommand(ErsId, y2)));

        // Aktivan predmet i dalje može imati izvođenje.
        Assert.DoesNotThrowAsync(async () =>
            await _createOffering.HandleAsync(new CreateCourseOfferingCommand(OibId, y2)));
    }

    [Test]
    public async Task CreateOffering_ReactivatedCourse_IsAllowedAgain()
    {
        var yearId = await CreateYear("2026/2027", 2026);
        _ers.IsActive = false;
        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _createOffering.HandleAsync(new CreateCourseOfferingCommand(ErsId, yearId)));

        _ers.IsActive = true;

        Assert.DoesNotThrowAsync(async () =>
            await _createOffering.HandleAsync(new CreateCourseOfferingCommand(ErsId, yearId)));
    }

    [Test]
    public async Task CreateOffering_UnknownCourse_IsRejected()
    {
        var yearId = await CreateYear("2026/2027", 2026);

        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _createOffering.HandleAsync(new CreateCourseOfferingCommand(Guid.NewGuid(), yearId)));
    }

    [Test]
    public void CreateOffering_UnknownAcademicYear_IsRejected()
    {
        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _createOffering.HandleAsync(new CreateCourseOfferingCommand(ErsId, Guid.NewGuid())));
    }

    // ---------- 4) Prelazi stanja izvođenja ----------

    private static CourseOffering NewOffering() =>
        new(Guid.NewGuid(), ErsId, Guid.NewGuid());

    [Test]
    public void NewOffering_StartsInPreparation_AndNotArchived()
    {
        var offering = NewOffering();

        Assert.That(offering.State, Is.EqualTo(OfferingState.InPreparation));
        Assert.That(offering.IsArchived, Is.False);
    }

    [Test]
    public void ChangeState_InPreparationToActive_IsAllowed()
    {
        var offering = NewOffering();

        offering.ChangeState(OfferingState.Active);

        Assert.That(offering.State, Is.EqualTo(OfferingState.Active));
    }

    [Test]
    public void ChangeState_ActiveToCompleted_IsAllowed()
    {
        var offering = NewOffering();
        offering.ChangeState(OfferingState.Active);

        offering.ChangeState(OfferingState.Completed);

        Assert.That(offering.State, Is.EqualTo(OfferingState.Completed));
    }

    [Test]
    public void ChangeState_ActiveBackToInPreparation_IsRejected()
    {
        var offering = NewOffering();
        offering.ChangeState(OfferingState.Active);

        Assert.Throws<InvalidOperationException>(() =>
            offering.ChangeState(OfferingState.InPreparation));
        Assert.That(offering.State, Is.EqualTo(OfferingState.Active));
    }

    [TestCase(OfferingState.Active)]
    [TestCase(OfferingState.InPreparation)]
    public void ChangeState_FromCompleted_IsRejected(OfferingState target)
    {
        var offering = NewOffering();
        offering.ChangeState(OfferingState.Active);
        offering.ChangeState(OfferingState.Completed);

        Assert.Throws<InvalidOperationException>(() => offering.ChangeState(target));
        Assert.That(offering.State, Is.EqualTo(OfferingState.Completed));
    }

    [Test]
    public void ChangeState_ToSameState_IsRejected()
    {
        var offering = NewOffering();

        Assert.Throws<InvalidOperationException>(() =>
            offering.ChangeState(OfferingState.InPreparation));

        offering.ChangeState(OfferingState.Active);
        Assert.Throws<InvalidOperationException>(() =>
            offering.ChangeState(OfferingState.Active));
        Assert.That(offering.State, Is.EqualTo(OfferingState.Active));
    }

    [Test]
    public void ChangeState_SkippingActive_IsRejected_AndStateIsUnchanged()
    {
        var offering = NewOffering();

        Assert.Throws<InvalidOperationException>(() =>
            offering.ChangeState(OfferingState.Completed));
        Assert.That(offering.State, Is.EqualTo(OfferingState.InPreparation));
    }

    [Test]
    public void ChangeState_DoesNotArchiveOffering()
    {
        // Završetak i arhiviranje su različite operacije (ST-004 / ST-091).
        var offering = NewOffering();
        offering.ChangeState(OfferingState.Active);
        offering.ChangeState(OfferingState.Completed);

        Assert.That(offering.IsArchived, Is.False);
    }
}

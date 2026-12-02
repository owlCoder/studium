using Application.Academic;
using Application.Access;
using Domain.Academic;
using Infrastructure.Academic;
using Infrastructure.Demo;
using NUnit.Framework;

namespace Tests.Academic;

[TestFixture]
public class CourseOfferingTests
{
    private static readonly Guid ErsId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static (CreateAcademicYearHandler yearHandler,
                    CreateCourseOfferingHandler offeringHandler,
                    InMemoryCourseOfferingRepository offerings)
        CreateHandlers()
    {
        var years = new InMemoryAcademicYearRepository();
        var offerings = new InMemoryCourseOfferingRepository();
        var courses = DemoData.CreateCourseReader();

        return (new CreateAcademicYearHandler(years),
                new CreateCourseOfferingHandler(offerings, years, courses),
                offerings);
    }

    private static CreateAcademicYearCommand Year(string label) =>
        new(label, new DateTime(2026, 10, 1), new DateTime(2027, 9, 30));

    private static async Task<Guid> NewYear(CreateAcademicYearHandler handler, string label) =>
        (await handler.HandleAsync(Year(label))).Value;

    private static CreateCourseOfferingCommand AsAdmin(Guid courseId, Guid yearId) =>
        new(new UserContext(Guid.NewGuid(), UserRole.Administrator), courseId, yearId);

    // ---------- otvaranje izvođenja ----------

    [Test]
    public async Task CreateOffering_ValidData_Succeeds()
    {
        var (yearHandler, offeringHandler, offerings) = CreateHandlers();
        var yearId = await NewYear(yearHandler, "2026/2027");

        var result = await offeringHandler.HandleAsync(AsAdmin(ErsId, yearId));

        Assert.That(result.IsSuccess, Is.True);
        var saved = await offerings.GetByIdAsync(result.Value);
        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.State, Is.EqualTo(OfferingState.InPreparation));
    }

    [Test]
    public async Task CreateOffering_SameCourseSameYear_IsRejected()
    {
        var (yearHandler, offeringHandler, _) = CreateHandlers();
        var yearId = await NewYear(yearHandler, "2026/2027");
        await offeringHandler.HandleAsync(AsAdmin(ErsId, yearId));

        var second = await offeringHandler.HandleAsync(AsAdmin(ErsId, yearId));

        Assert.That(second.IsFailure, Is.True);
        Assert.That(second.Error, Is.EqualTo("Izvođenje tog predmeta u toj akademskoj godini već postoji."));
    }

    [Test]
    public async Task CreateOffering_SameCourseDifferentYear_Succeeds()
    {
        var (yearHandler, offeringHandler, _) = CreateHandlers();
        var y1 = await NewYear(yearHandler, "2026/2027");
        var y2 = await NewYear(yearHandler, "2027/2028");

        await offeringHandler.HandleAsync(AsAdmin(ErsId, y1));
        var second = await offeringHandler.HandleAsync(AsAdmin(ErsId, y2));

        Assert.That(second.IsSuccess, Is.True);
    }

    [Test]
    public async Task CreateOffering_ParallelRequests_OnlyOneIsSaved()
    {
        var (yearHandler, offeringHandler, _) = CreateHandlers();
        var yearId = await NewYear(yearHandler, "2026/2027");

        var tasks = Enumerable.Range(0, 20)
            .Select(_ => offeringHandler.HandleAsync(AsAdmin(ErsId, yearId)));

        var results = await Task.WhenAll(tasks);

        Assert.That(results.Count(r => r.IsSuccess), Is.EqualTo(1));
    }

    // ---------- domen: pravljenje i prelazi stanja ----------

    [Test]
    public void Create_EmptyCourse_IsRejected()
    {
        var result = CourseOffering.Create(Guid.NewGuid(), Guid.Empty, Guid.NewGuid());

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Predmet mora biti zadat."));
    }

    [Test]
    public void ChangeState_ForwardOnly()
    {
        var offering = CourseOffering.Create(Guid.NewGuid(), ErsId, Guid.NewGuid()).Value!;

        offering.ChangeState(OfferingState.Active);
        offering.ChangeState(OfferingState.Completed);
        var back = offering.ChangeState(OfferingState.Active);

        Assert.That(back.IsFailure, Is.True);
        Assert.That(offering.State, Is.EqualTo(OfferingState.Completed));
    }

    [Test]
    public void ChangeState_SkippingActive_IsRejected_AndStateUnchanged()
    {
        var offering = CourseOffering.Create(Guid.NewGuid(), ErsId, Guid.NewGuid()).Value!;

        var result = offering.ChangeState(OfferingState.Completed);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(offering.State, Is.EqualTo(OfferingState.InPreparation));
    }

    // ---------- akademske godine ----------

    [Test]
    public async Task CreateAcademicYear_DuplicateLabel_IsRejected()
    {
        var (yearHandler, _, _) = CreateHandlers();
        await yearHandler.HandleAsync(Year("2026/2027"));

        var second = await yearHandler.HandleAsync(Year("2026/2027"));

        Assert.That(second.IsFailure, Is.True);
    }

    [Test]
    public void AcademicYear_StartAfterEnd_IsRejected()
    {
        var result = AcademicYear.Create(Guid.NewGuid(), "2026/2027",
            new DateTime(2027, 9, 30), new DateTime(2026, 10, 1));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Početak godine mora prethoditi završetku."));
    }
}

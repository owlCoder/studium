using Application.Access;
using Application.Academic;
using Domain.Academic;
using Infrastructure.Academic;
using Infrastructure.Demo;
using NUnit.Framework;

namespace Tests.Academic;

[TestFixture]
public class CourseOfferingTests
{
    private static readonly Guid ErsId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly UserContext Admin = new(Guid.NewGuid(), UserRole.Administrator);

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
                new(Admin, label, new DateTime(2026, 10, 1), new DateTime(2027, 9, 30));

    // Kreiranje akademske godine preko Result<Guid>.
    private static async Task<Guid> CreateYear(CreateAcademicYearHandler handler, string label)
    {
        var result = await handler.HandleAsync(Year(label));

        Assert.That(result.IsSuccess, Is.True, result.Error);

        return result.Value;
    }

    private static CourseOffering NewOffering()
    {
        var created = CourseOffering.Create(Guid.NewGuid(), ErsId, Guid.NewGuid());
        Assert.That(created.IsSuccess, Is.True, created.Error);
        return created.Value!;
    }

    [Test]
    public async Task CreateOffering_ValidData_Succeeds()
    {
        var (yearHandler, offeringHandler, offerings) = CreateHandlers();
        var yearId = await CreateYear(yearHandler, "2026/2027");

        var result = await offeringHandler.HandleAsync(new CreateCourseOfferingCommand(Admin, ErsId, yearId));

        Assert.That(result.IsSuccess, Is.True, result.Error);
        var saved = await offerings.GetByIdAsync(result.Value);
        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.State, Is.EqualTo(OfferingState.InPreparation));
    }

    [Test]
    public async Task CreateOffering_SameCourseSameYear_IsRejected()
    {
        var (yearHandler, offeringHandler, _) = CreateHandlers();
        var yearId = await CreateYear(yearHandler, "2026/2027");
        await offeringHandler.HandleAsync(new CreateCourseOfferingCommand(Admin, ErsId, yearId));

        var second = await offeringHandler.HandleAsync(new CreateCourseOfferingCommand(Admin, ErsId, yearId));

        Assert.That(second.IsFailure, Is.True);
        Assert.That(second.Error, Does.Contain("već postoji"));
    }

    [Test]
    public async Task CreateOffering_SameCourseDifferentYear_Succeeds()
    {
        var (yearHandler, offeringHandler, _) = CreateHandlers();
        var y1 = await CreateYear(yearHandler, "2026/2027");
        var y2 = await CreateYear(yearHandler, "2027/2028");

        await offeringHandler.HandleAsync(new CreateCourseOfferingCommand(Admin, ErsId, y1));
        var second = await offeringHandler.HandleAsync(new CreateCourseOfferingCommand(Admin, ErsId, y2));

        Assert.That(second.IsSuccess, Is.True, second.Error);
        Assert.That(second.Value, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public async Task CreateOffering_NonExistingCourse_IsRejected()
    {
        var (yearHandler, offeringHandler, _) = CreateHandlers();
        var yearId = await CreateYear(yearHandler, "2026/2027");

        var result = await offeringHandler.HandleAsync(new CreateCourseOfferingCommand(Admin, Guid.NewGuid(), yearId));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Predmet ne postoji."));
    }

    [Test]
    public async Task CreateOffering_NonExistingYear_IsRejected()
    {
        var (_, offeringHandler, _) = CreateHandlers();

        var result = await offeringHandler.HandleAsync(new CreateCourseOfferingCommand(Admin, ErsId, Guid.NewGuid()));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Akademska godina ne postoji."));
    }

    [Test]
    public async Task CreateOffering_ByTeacher_IsRejected()
    {
        var (yearHandler, offeringHandler, offerings) = CreateHandlers();
        var yearId = await CreateYear(yearHandler, "2026/2027");
        var teacher = new UserContext(Guid.NewGuid(), UserRole.Teacher);

        var result = await offeringHandler.HandleAsync(new CreateCourseOfferingCommand(teacher, ErsId, yearId));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Samo administrator može otvoriti izvođenje predmeta."));
        Assert.That(await offerings.ExistsAsync(ErsId, yearId), Is.False);
    }

    [Test]
    public void CreateOffering_EmptyCourse_IsRejectedByDomain()
    {
        var result = CourseOffering.Create(Guid.NewGuid(), Guid.Empty, Guid.NewGuid());

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Predmet mora biti zadat."));
    }

    [Test]
    public async Task CreateAcademicYear_DuplicateLabel_IsRejected()
    {
        var (yearHandler, _, _) = CreateHandlers();

        var first = await yearHandler.HandleAsync(Year("2026/2027"));
        Assert.That(first.IsSuccess, Is.True);

        var second = await yearHandler.HandleAsync(Year("2026/2027"));

        Assert.That(second.IsFailure, Is.True);
        Assert.That(second.Error, Is.Not.Empty);
    }

    [Test]
    public void AcademicYear_StartAfterEnd_IsRejected()
    {
        var result = AcademicYear.Create(
            Guid.NewGuid(), "2026/2027",
            new DateTime(2027, 9, 30), new DateTime(2026, 10, 1));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Empty);
    }

    [Test]
    public void ChangeState_ForwardOnly()
    {
        var offering = NewOffering();

        Assert.That(offering.ChangeState(OfferingState.Active).IsSuccess, Is.True);
        Assert.That(offering.ChangeState(OfferingState.Completed).IsSuccess, Is.True);

        var back = offering.ChangeState(OfferingState.Active);

        Assert.That(back.IsFailure, Is.True);
        Assert.That(offering.State, Is.EqualTo(OfferingState.Completed));
    }

    [Test]
    public void ChangeState_SkippingActive_IsRejected()
    {
        var offering = NewOffering();

        var result = offering.ChangeState(OfferingState.Completed);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(offering.State, Is.EqualTo(OfferingState.InPreparation));
    }

    [Test]
    public async Task CreateOffering_ParallelRequests_OnlyOneIsSaved()
    {
        var (yearHandler, offeringHandler, _) = CreateHandlers();
        var yearId = await CreateYear(yearHandler, "2026/2027");

        var tasks = Enumerable.Range(0, 20).Select(async _ =>
        {
            var result = await offeringHandler.HandleAsync(new CreateCourseOfferingCommand(Admin, ErsId, yearId));
            return result.IsSuccess;
        });

        var results = await Task.WhenAll(tasks);

        Assert.That(results.Count(r => r), Is.EqualTo(1));
    }
}

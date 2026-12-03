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
    private static readonly UserContext Admin =
        new(Guid.NewGuid(), UserRole.Administrator);

    private static readonly Guid ErsId =
        Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static (
        CreateAcademicYearHandler yearHandler,
        CreateCourseOfferingHandler offeringHandler,
        InMemoryCourseOfferingRepository offerings)
        CreateHandlers()
    {
        var years = new InMemoryAcademicYearRepository();
        var offerings = new InMemoryCourseOfferingRepository();
        var courses = DemoData.CreateCourseReader();

        return (
            new CreateAcademicYearHandler(years),
            new CreateCourseOfferingHandler(offerings, years, courses),
            offerings);
    }

    private static CreateAcademicYearCommand Year(string label) =>
        new(
            label,
            new DateTime(2026, 10, 1),
            new DateTime(2027, 9, 30));

    // Kreiranje akademske godine preko Result<Guid>.
    private static async Task<Guid> CreateYear(
        CreateAcademicYearHandler handler,
        string label)
    {
        var result = await handler.HandleAsync(Admin, Year(label));

        Assert.That(result.IsSuccess, Is.True, result.Error);

        return result.Value!;
    }

    [Test]
    public async Task CreateOffering_ValidData_Succeeds()
    {
        var (yearHandler, offeringHandler, offerings) = CreateHandlers();

        var yearId = await CreateYear(yearHandler, "2026/2027");

        var id = await offeringHandler.HandleAsync(Admin,
            new CreateCourseOfferingCommand(ErsId, yearId));

        var saved = await offerings.GetByIdAsync(id);

        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.State, Is.EqualTo(OfferingState.InPreparation));
    }

    [Test]
    public async Task CreateOffering_SameCourseSameYear_IsRejected()
    {
        var (yearHandler, offeringHandler, _) = CreateHandlers();

        var yearId = await CreateYear(yearHandler, "2026/2027");

        await offeringHandler.HandleAsync(Admin,
            new CreateCourseOfferingCommand(ErsId, yearId));

        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await offeringHandler.HandleAsync(Admin,
                new CreateCourseOfferingCommand(ErsId, yearId)));
    }

    [Test]
    public async Task CreateOffering_SameCourseDifferentYear_Succeeds()
    {
        var (yearHandler, offeringHandler, _) = CreateHandlers();

        var y1 = await CreateYear(yearHandler, "2026/2027");
        var y2 = await CreateYear(yearHandler, "2027/2028");

        await offeringHandler.HandleAsync(Admin,
            new CreateCourseOfferingCommand(ErsId, y1));

        var second = await offeringHandler.HandleAsync(Admin,
            new CreateCourseOfferingCommand(ErsId, y2));

        Assert.That(second, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public async Task CreateAcademicYear_DuplicateLabel_IsRejected()
    {
        var (yearHandler, _, _) = CreateHandlers();

        var first = await yearHandler.HandleAsync(Admin, Year("2026/2027"));

        Assert.That(first.IsSuccess, Is.True);

        var second = await yearHandler.HandleAsync(Admin, Year("2026/2027"));

        Assert.That(second.IsFailure, Is.True);
        Assert.That(second.Error, Is.Not.Empty);
    }

    [Test]
    public void AcademicYear_StartAfterEnd_IsRejected()
    {
        var result = AcademicYear.Create(
            Guid.NewGuid(),
            "2026/2027",
            new DateTime(2027, 9, 30),
            new DateTime(2026, 10, 1));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Empty);
    }

    [Test]
    public void ChangeState_ForwardOnly()
    {
        var offering = new CourseOffering(
            Guid.NewGuid(),
            ErsId,
            Guid.NewGuid());

        offering.ChangeState(OfferingState.Active);
        offering.ChangeState(OfferingState.Completed);

        Assert.That(
            offering.State,
            Is.EqualTo(OfferingState.Completed));

        Assert.Throws<InvalidOperationException>(() =>
            offering.ChangeState(OfferingState.Active));
    }

    [Test]
    public void ChangeState_SkippingActive_IsRejected()
    {
        var offering = new CourseOffering(
            Guid.NewGuid(),
            ErsId,
            Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            offering.ChangeState(OfferingState.Completed));
    }

    [Test]
    public async Task CreateOffering_ParallelRequests_OnlyOneIsSaved()
    {
        var (yearHandler, offeringHandler, offerings) = CreateHandlers();

        var yearId = await CreateYear(yearHandler, "2026/2027");

        var tasks = Enumerable.Range(0, 20).Select(async _ =>
        {
            try
            {
                await offeringHandler.HandleAsync(Admin,
                    new CreateCourseOfferingCommand(ErsId, yearId));

                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        });

        var results = await Task.WhenAll(tasks);

        Assert.That(results.Count(r => r), Is.EqualTo(1));
    }
}

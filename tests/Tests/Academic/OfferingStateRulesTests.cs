using Application.Academic;
using Application.Access;
using Domain.Academic;
using Domain.Courses;
using Infrastructure.Academic;
using Infrastructure.Courses;
using NUnit.Framework;

namespace Tests.Academic;

/// <summary>
/// ST-004: pravila za izvođenja predmeta — neaktivan predmet i prelazi stanja.
/// Greške se proveravaju preko Result-a (bez izuzetaka).
/// </summary>
[TestFixture]
public sealed class OfferingStateRulesTests
{
    // ---------- prelazi stanja (domen) ----------

    private static CourseOffering NewOffering() =>
        CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()).Value!;

    [Test]
    public void NewOffering_StartsInPreparation_AndIsNotArchived()
    {
        var offering = NewOffering();

        Assert.That(offering.State, Is.EqualTo(OfferingState.InPreparation));
        Assert.That(offering.IsArchived, Is.False);
    }

    [Test]
    public void ChangeState_FullForwardPath_Succeeds()
    {
        var offering = NewOffering();

        var toActive = offering.ChangeState(OfferingState.Active);
        var toCompleted = offering.ChangeState(OfferingState.Completed);

        Assert.That(toActive.IsSuccess, Is.True);
        Assert.That(toCompleted.IsSuccess, Is.True);
        Assert.That(offering.State, Is.EqualTo(OfferingState.Completed));
    }

    [Test]
    public void ChangeState_BackwardFromActive_IsRejected_AndStateUnchanged()
    {
        var offering = NewOffering();
        offering.ChangeState(OfferingState.Active);

        var result = offering.ChangeState(OfferingState.InPreparation);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Empty);
        Assert.That(offering.State, Is.EqualTo(OfferingState.Active));
    }

    [TestCase(OfferingState.InPreparation)]
    [TestCase(OfferingState.Active)]
    [TestCase(OfferingState.Completed)]
    public void ChangeState_FromCompleted_IsRejected_AndStateUnchanged(OfferingState target)
    {
        var offering = NewOffering();
        offering.ChangeState(OfferingState.Active);
        offering.ChangeState(OfferingState.Completed);

        var result = offering.ChangeState(target);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(offering.State, Is.EqualTo(OfferingState.Completed));
    }

    [TestCase(OfferingState.InPreparation)]
    [TestCase(OfferingState.Active)]
    public void ChangeState_ToSameState_IsRejected(OfferingState state)
    {
        var offering = NewOffering();
        if (state == OfferingState.Active)
        {
            offering.ChangeState(OfferingState.Active);
        }

        var result = offering.ChangeState(state);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(offering.State, Is.EqualTo(state));
    }

    // ---------- neaktivan predmet (handler) ----------

    [Test]
    public async Task CreateOffering_ForInactiveCourse_IsRejected_AndNothingSaved()
    {
        var course = new Course(Guid.NewGuid(), "NEA", "Neaktivan predmet") { IsActive = false };
        var courses = new InMemoryCourseReader(new[] { course });
        var years = new InMemoryAcademicYearRepository();
        var offerings = new InMemoryCourseOfferingRepository();

        var yearId = (await new CreateAcademicYearHandler(years).HandleAsync(
            new CreateAcademicYearCommand(TestUsers.Admin,"2026/2027", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30)))).Value;

        var handler = new CreateCourseOfferingHandler(offerings, years, courses);
        var admin = new UserContext(Guid.NewGuid(), UserRole.Administrator);

        var result = await handler.HandleAsync(new CreateCourseOfferingCommand(admin, course.Id, yearId));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Empty);
        Assert.That(await offerings.ExistsAsync(course.Id, yearId), Is.False);
    }
}

using Application.Academic;
using Application.Access;
using Application.Staff;
using Domain.Academic;
using Domain.Common;
using Domain.Staff;
using Infrastructure.Academic;
using Infrastructure.Demo;
using Infrastructure.Staff;
using NUnit.Framework;

namespace Tests.Academic;

/// <summary>ST-004: pregled akademske godine sa izvođenjima (stanje, arhiviranost, odgovorni nastavnik).</summary>
[TestFixture]
public sealed class AcademicYearOverviewTests
{
    private static readonly UserContext Admin = new(Guid.NewGuid(), UserRole.Administrator);

    private InMemoryAcademicYearRepository _years = null!;
    private InMemoryCourseOfferingRepository _offerings = null!;
    private InMemoryTeachingAssignmentRepository _assignments = null!;
    private InMemoryUserDirectory _users = null!;
    private GetAcademicYearOverviewHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _years = new InMemoryAcademicYearRepository();
        _offerings = new InMemoryCourseOfferingRepository();
        _assignments = new InMemoryTeachingAssignmentRepository();
        _users = new InMemoryUserDirectory();
        _handler = new GetAcademicYearOverviewHandler(
            _years, _offerings, DemoData.CreateCourseReader(), _assignments, _users);
    }

    private async Task<AcademicYear> AddYear(string label, int startYear)
    {
        var created = AcademicYear.Create(
            Guid.NewGuid(), label, new DateTime(startYear, 10, 1), new DateTime(startYear + 1, 9, 30));
        Assert.That(created.IsSuccess, Is.True, created.Error);
        Assert.That(await _years.TryAddAsync(created.Value!), Is.True);
        return created.Value!;
    }

    private async Task<CourseOffering> AddOffering(Guid courseId, Guid yearId)
    {
        var created = CourseOffering.Create(Guid.NewGuid(), courseId, yearId);
        Assert.That(created.IsSuccess, Is.True, created.Error);
        Assert.That(await _offerings.TryAddAsync(created.Value!), Is.True);
        return created.Value!;
    }

    private async Task<TeachingAssignment> AddResponsible(Guid offeringId, string firstName, string lastName)
    {
        var userId = Guid.NewGuid();
        _users.Add(new UserInfo(userId, firstName.ToLowerInvariant(), firstName, lastName, UserRole.Teacher, true));
        var assignment = new TeachingAssignment(Guid.NewGuid(), offeringId, userId, Responsibility.ResponsibleTeacher);
        Assert.That(await _assignments.TryAddAsync(assignment), Is.True);
        return assignment;
    }

    private Task<Result<AcademicYearOverview>> Overview(UserContext user, Guid yearId) => _handler.HandleAsync(new GetAcademicYearOverviewQuery(user, yearId));

    // ---------- Pozitivni scenariji ----------

    [Test]
    public async Task Admin_SeesAllOfferings_WithCourseStateAndResponsibleTeacher()
    {
        var year = await AddYear("2026/2027", 2026);
        var ers = await AddOffering(DemoData.ErsId, year.Id);
        await AddOffering(DemoData.OibId, year.Id);
        Assert.That(ers.ChangeState(OfferingState.Active).IsSuccess, Is.True);
        await _offerings.UpdateAsync(ers);
        await AddResponsible(ers.Id, "Marko", "Marković");

        var result = await Overview(Admin, year.Id);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        var items = result.Value!.Offerings;
        Assert.That(items.Count, Is.EqualTo(2));
        Assert.That(items[0].CourseCode, Is.EqualTo("ERS"));
        Assert.That(items[0].CourseName, Is.EqualTo("Elementi razvoja softvera"));
        Assert.That(items[0].State, Is.EqualTo(OfferingState.Active));
        Assert.That(items[0].ResponsibleTeacher, Is.EqualTo("Marko Marković"));
        Assert.That(items[1].CourseCode, Is.EqualTo("OIB"));
        Assert.That(items[1].State, Is.EqualTo(OfferingState.InPreparation));
        Assert.That(items[1].ResponsibleTeacher, Is.EqualTo(GetAcademicYearOverviewHandler.NoResponsibleTeacher));
    }

    [Test]
    public async Task Overview_ShowsOnlyOfferingsOfSelectedYear()
    {
        var first = await AddYear("2026/2027", 2026);
        var second = await AddYear("2027/2028", 2027);
        await AddOffering(DemoData.ErsId, first.Id);
        await AddOffering(DemoData.OibId, second.Id);

        var result = await Overview(Admin, first.Id);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value!.Offerings.Count, Is.EqualTo(1));
        Assert.That(result.Value.Offerings[0].CourseCode, Is.EqualTo("ERS"));
    }

    [Test]
    public async Task ArchivedOffering_IsClearlyMarked()
    {
        var year = await AddYear("2026/2027", 2026);
        var ers = await AddOffering(DemoData.ErsId, year.Id);
        await AddOffering(DemoData.OibId, year.Id);
        Assert.That(ers.ChangeState(OfferingState.Active).IsSuccess, Is.True);
        Assert.That(ers.ChangeState(OfferingState.Completed).IsSuccess, Is.True);
        Assert.That(ers.Archive().IsSuccess, Is.True);
        await _offerings.UpdateAsync(ers);

        var result = await Overview(Admin, year.Id);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value!.Offerings[0].IsArchived, Is.True);
        Assert.That(result.Value.Offerings[1].IsArchived, Is.False);
        var lines = AcademicYearOverviewText.Format(result.Value);
        Assert.That(lines[1], Does.Contain(AcademicYearOverviewText.ArchivedMark));
        Assert.That(lines[2], Does.Not.Contain(AcademicYearOverviewText.ArchivedMark));
    }

    [Test]
    public async Task RemovedResponsibleTeacher_IsNotShown()
    {
        var year = await AddYear("2026/2027", 2026);
        var ers = await AddOffering(DemoData.ErsId, year.Id);
        var assignment = await AddResponsible(ers.Id, "Marko", "Marković");
        var removed = new TeachingAssignment(
            assignment.Id, assignment.OfferingId, assignment.UserId, assignment.Responsibility,
            Guid.NewGuid(), DateTimeOffset.UtcNow);
        Assert.That(await _assignments.UpdateAsync(removed), Is.True);

        var result = await Overview(Admin, year.Id);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value!.Offerings[0].ResponsibleTeacher,
            Is.EqualTo(GetAcademicYearOverviewHandler.NoResponsibleTeacher));
    }

    [Test]
    public async Task YearWithoutOfferings_ReturnsEmptyList_AndClearMessage()
    {
        var year = await AddYear("2026/2027", 2026);

        var result = await Overview(Admin, year.Id);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value!.Offerings.Count, Is.EqualTo(0));
        var lines = AcademicYearOverviewText.Format(result.Value);
        Assert.That(lines[1], Does.Contain("nema izvođenja"));
    }

    [Test]
    public async Task OfferingOfCourseMissingFromCatalog_ShowsPlaceholder()
    {
        var year = await AddYear("2026/2027", 2026);
        await AddOffering(Guid.NewGuid(), year.Id);

        var result = await Overview(Admin, year.Id);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value!.Offerings[0].CourseName, Is.EqualTo(GetAcademicYearOverviewHandler.UnknownCourseName));
    }

    // ---------- Negativni scenariji ----------

    [Test]
    public async Task UnknownYear_ReturnsClearFailure()
    {
        var result = await Overview(Admin, Guid.NewGuid());

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Akademska godina ne postoji."));
    }

    [Test]
    public async Task NotLoggedIn_IsRejected()
    {
        var year = await AddYear("2026/2027", 2026);

        var result = await Overview(null!, year.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Korisnik nije prijavljen."));
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    public async Task NonAdministrator_IsRejected(UserRole role)
    {
        var year = await AddYear("2026/2027", 2026);

        var result = await Overview(new UserContext(Guid.NewGuid(), role), year.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("Samo administrator"));
    }

    [Test]
    public async Task InvalidUser_IsRejected()
    {
        var year = await AddYear("2026/2027", 2026);

        var result = await Overview(new UserContext(Guid.Empty, UserRole.Administrator), year.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Korisnik nije prijavljen."));
    }
}

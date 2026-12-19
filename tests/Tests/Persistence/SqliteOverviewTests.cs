using Application.Academic;
using Application.Access;
using Application.Staff;
using Domain.Academic;
using Domain.Staff;
using Infrastructure.Demo;
using Infrastructure.Persistence;
using Infrastructure.Staff;
using NUnit.Framework;

namespace Tests.Persistence;

/// <summary>ST-004: pregled godine i čitanje izvođenja po godini nad trajno sačuvanim podacima.</summary>
[TestFixture]
public sealed class SqliteOverviewTests
{
    private string _path = null!;

    [SetUp]
    public void SetUp()
    {
        _path = Path.Combine(Path.GetTempPath(), $"studium-overview-{Guid.NewGuid():N}.db");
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

    private static AcademicYear NewYear(string label, int startYear)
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

    [Test]
    public async Task ListByYear_ReturnsOnlyThatYear_AfterRestart()
    {
        var store = Restart();
        var years = new SqliteAcademicYearRepository(store);
        var first = NewYear("2026/2027", 2026);
        var second = NewYear("2027/2028", 2027);
        await years.TryAddAsync(first);
        await years.TryAddAsync(second);
        var offerings = new SqliteCourseOfferingRepository(store);
        await offerings.TryAddAsync(NewOffering(DemoData.ErsId, first.Id));
        await offerings.TryAddAsync(NewOffering(DemoData.OibId, first.Id));
        await offerings.TryAddAsync(NewOffering(DemoData.ErsId, second.Id));

        var restarted = new SqliteCourseOfferingRepository(Restart());
        var listed = await restarted.ListByYearAsync(first.Id);

        Assert.That(listed.Count, Is.EqualTo(2));
        Assert.That(listed.All(o => o.AcademicYearId == first.Id), Is.True);
    }

    [Test]
    public async Task ListByYear_UnknownYear_ReturnsEmptyList()
    {
        var repository = new SqliteCourseOfferingRepository(Restart());

        var listed = await repository.ListByYearAsync(Guid.NewGuid());

        Assert.That(listed.Count, Is.EqualTo(0));
    }

    [Test]
    public async Task Overview_AfterRestart_ShowsSameData()
    {
        var store = Restart();
        var year = NewYear("2026/2027", 2026);
        await new SqliteAcademicYearRepository(store).TryAddAsync(year);
        var offerings = new SqliteCourseOfferingRepository(store);
        var ers = NewOffering(DemoData.ErsId, year.Id);
        await offerings.TryAddAsync(ers);
        Assert.That(ers.ChangeState(OfferingState.Active).IsSuccess, Is.True);
        await offerings.UpdateAsync(ers);

        var teacherId = Guid.NewGuid();
        var users = new InMemoryUserDirectory();
        users.Add(new UserInfo(teacherId, "marko", "Marko", "Marković", UserRole.Teacher, true));
        await new SqliteTeachingAssignmentRepository(store).TryAddAsync(
            new TeachingAssignment(Guid.NewGuid(), ers.Id, teacherId, Responsibility.ResponsibleTeacher));

        // Ponovno pokretanje: ništa iz memorije, samo fajl.
        var restarted = Restart();
        var handler = new GetAcademicYearOverviewHandler(
            new SqliteAcademicYearRepository(restarted),
            new SqliteCourseOfferingRepository(restarted),
            DemoData.CreateCourseReader(),
            new SqliteTeachingAssignmentRepository(restarted),
            users);

        var result = await handler.HandleAsync(
            new GetAcademicYearOverviewQuery(new UserContext(Guid.NewGuid(), UserRole.Administrator), year.Id));

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value!.Label, Is.EqualTo("2026/2027"));
        Assert.That(result.Value.Offerings.Count, Is.EqualTo(1));
        Assert.That(result.Value.Offerings[0].CourseCode, Is.EqualTo("ERS"));
        Assert.That(result.Value.Offerings[0].State, Is.EqualTo(OfferingState.Active));
        Assert.That(result.Value.Offerings[0].ResponsibleTeacher, Is.EqualTo("Marko Marković"));
    }
}

using Application.Academic;
using Application.Access;
using Infrastructure.Academic;
using Infrastructure.Demo;
using NUnit.Framework;

namespace Tests.Academic;

[TestFixture]
public sealed class OfferingScenarioTests
{
    private CreateAcademicYearHandler _createYear = null!;
    private CreateCourseOfferingHandler _createOffering = null!;
    private Guid _courseId;

    [SetUp]
    public async Task SetUp()
    {
        var reader = DemoData.CreateCourseReader();
        var years = new InMemoryAcademicYearRepository();
        var offerings = new InMemoryCourseOfferingRepository();

        _createYear = new CreateAcademicYearHandler(years);
        _createOffering = new CreateCourseOfferingHandler(offerings, years, reader);
        _courseId = (await reader.ListAsync()).First(c => c.IsActive).Id;
    }

    private static CreateAcademicYearCommand ValidYear(string label = "2026/2027") =>
        new(label, new DateTime(2026, 10, 1), new DateTime(2027, 9, 30));

    private static CreateCourseOfferingCommand AsAdmin(Guid courseId, Guid yearId) =>
        new(new UserContext(Guid.NewGuid(), UserRole.Administrator), courseId, yearId);

    // ---------- akademske godine (kod kolege, još koristi izuzetke) ----------

    [Test]
    public async Task CreateYear_ReturnsNewId()
    {
        var id = await _createYear.HandleAsync(ValidYear());

        Assert.That(id, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public async Task CreateYear_RejectsDuplicateLabel()
    {
        await _createYear.HandleAsync(ValidYear());

        Assert.CatchAsync<InvalidOperationException>(
            async () => await _createYear.HandleAsync(ValidYear()));
    }

    [Test]
    public void CreateYear_RejectsStartAfterEnd()
    {
        var command = new CreateAcademicYearCommand(
            "2030/2031", new DateTime(2031, 9, 30), new DateTime(2030, 10, 1));

        Assert.CatchAsync<ArgumentException>(
            async () => await _createYear.HandleAsync(command));
    }

    // ---------- izvođenja (Result, bez izuzetaka) ----------

    [Test]
    public async Task CreateOffering_ReturnsNewId()
    {
        var yearId = await _createYear.HandleAsync(ValidYear());

        var result = await _createOffering.HandleAsync(AsAdmin(_courseId, yearId));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public async Task CreateOffering_RejectsDuplicatePair()
    {
        var yearId = await _createYear.HandleAsync(ValidYear());
        await _createOffering.HandleAsync(AsAdmin(_courseId, yearId));

        var result = await _createOffering.HandleAsync(AsAdmin(_courseId, yearId));

        Assert.That(result.IsFailure, Is.True);
    }

    [Test]
    public async Task CreateOffering_RejectsUnknownYear()
    {
        var result = await _createOffering.HandleAsync(AsAdmin(_courseId, Guid.NewGuid()));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Akademska godina ne postoji."));
    }

    [Test]
    public async Task CreateOffering_RejectsUnknownCourse()
    {
        var yearId = await _createYear.HandleAsync(ValidYear());

        var result = await _createOffering.HandleAsync(AsAdmin(Guid.NewGuid(), yearId));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Predmet ne postoji."));
    }
}

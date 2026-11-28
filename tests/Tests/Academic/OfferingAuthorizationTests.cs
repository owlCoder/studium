using Application.Academic;
using Application.Access;
using Infrastructure.Academic;
using Infrastructure.Demo;
using NUnit.Framework;

namespace Tests.Academic;

/// <summary>
/// ST-004 + ST-002: izvođenje može otvoriti samo administrator.
/// </summary>
[TestFixture]
public sealed class OfferingAuthorizationTests
{
    private CreateCourseOfferingHandler _createOffering = null!;
    private InMemoryCourseOfferingRepository _offerings = null!;
    private Guid _courseId;
    private Guid _yearId;

    [SetUp]
    public async Task SetUp()
    {
        var courses = DemoData.CreateCourseReader();
        var years = new InMemoryAcademicYearRepository();
        _offerings = new InMemoryCourseOfferingRepository();

        _createOffering = new CreateCourseOfferingHandler(_offerings, years, courses);
        _courseId = (await courses.ListAsync()).First(c => c.IsActive).Id;
        _yearId = await new CreateAcademicYearHandler(years).HandleAsync(
            new CreateAcademicYearCommand("2026/2027", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30)));
    }

    private CreateCourseOfferingCommand CommandAs(UserContext user) =>
        new(user, _courseId, _yearId);

    [Test]
    public async Task Administrator_CanCreateOffering()
    {
        var admin = new UserContext(Guid.NewGuid(), UserRole.Administrator);

        var id = await _createOffering.HandleAsync(CommandAs(admin));

        Assert.That(await _offerings.GetByIdAsync(id), Is.Not.Null);
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    public async Task NonAdministrator_IsRejected_AndNothingIsSaved(UserRole role)
    {
        var user = new UserContext(Guid.NewGuid(), role);

        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _createOffering.HandleAsync(CommandAs(user)));

        Assert.That(await _offerings.ExistsAsync(_courseId, _yearId), Is.False);
    }

    [Test]
    public async Task UserWithoutId_IsRejected_AndNothingIsSaved()
    {
        var anonymous = new UserContext(Guid.Empty, UserRole.Administrator);

        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _createOffering.HandleAsync(CommandAs(anonymous)));

        Assert.That(await _offerings.ExistsAsync(_courseId, _yearId), Is.False);
    }
}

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
        _yearId = (await new CreateAcademicYearHandler(years).HandleAsync(
     new CreateAcademicYearCommand(TestUsers.Admin,"2026/2027", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30)))).Value;
    }

    private CreateCourseOfferingCommand CommandAs(UserRole role) =>
        new(new UserContext(Guid.NewGuid(), role), _courseId, _yearId);

    [Test]
    public async Task Administrator_CanCreateOffering()
    {
        // Act
        var result = await _createOffering.HandleAsync(CommandAs(UserRole.Administrator));

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await _offerings.ListByIdAsync(result.Value), Has.Count.EqualTo(1));
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    public async Task NonAdministrator_IsRejected_AndNothingIsSaved(UserRole role)
    {
        // Act
        var result = await _createOffering.HandleAsync(CommandAs(role));

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Samo administrator može otvoriti izvođenje predmeta."));
        Assert.That(await _offerings.ExistsAsync(_courseId, _yearId), Is.False);
    }

    [Test]
    public async Task InvalidUser_IsRejected_AndNothingIsSaved()
    {
        // Arrange
        var notLoggedIn = new UserContext(Guid.Empty, UserRole.Administrator);

        // Act
        var result = await _createOffering.HandleAsync(
            new CreateCourseOfferingCommand(notLoggedIn, _courseId, _yearId));

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Korisnik nije prijavljen."));
        Assert.That(await _offerings.ExistsAsync(_courseId, _yearId), Is.False);
    }
}

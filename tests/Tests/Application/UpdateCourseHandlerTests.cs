using Application.Courses;
using Domain.Courses;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
internal sealed class UpdateCourseHandlerTests
{
    private Mock<ICourseManagementRepository> _repository = null!;
    private Mock<ICourseOfferingLookup> _offerings = null!;
    private UpdateCourseHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new Mock<ICourseManagementRepository>();
        _offerings = new Mock<ICourseOfferingLookup>();

        _handler = new UpdateCourseHandler(
            _repository.Object,
            _offerings.Object);
    }

    [Test]
    public async Task HandleAsync_ValidData_UpdatesAndPersistsCourse()
    {
        var id = Guid.NewGuid();

        var course = new Course(
            id,
            "ERS-1",
            "Stari naziv",
            "Stari opis");

        _repository
            .Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        _offerings
            .Setup(l => l.HasActiveOfferings(id))
            .Returns(false);

        var result = await _handler.HandleAsync(
            new UpdateCourseCommand(
                id,
                " ers-2 ",
                "Novi naziv",
                "Novi opis"));

        Assert.That(result.IsSuccess, Is.True);

        Assert.That(course.Code, Is.EqualTo("ERS-2"));
        Assert.That(course.Name, Is.EqualTo("Novi naziv"));
        Assert.That(course.Description, Is.EqualTo("Novi opis"));

        _repository.Verify(
            r => r.UpdateAsync(course, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task HandleAsync_MissingCourse_ReturnsNotFound()
    {
        var id = Guid.NewGuid();

        _repository
            .Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Course?)null);

        var result = await _handler.HandleAsync(
            new UpdateCourseCommand(
                id,
                "ERS-2",
                "Novi naziv",
                "Novi opis"));

        Assert.That(result.IsFailure, Is.True);

        Assert.That(
            result.Error,
            Is.EqualTo(UpdateCourseErrorCodes.CourseNotFound));

        _repository.Verify(
            r => r.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [TestCase("", "Novi naziv")]
    [TestCase("ERS-2", "  ")]
    public async Task HandleAsync_InvalidData_ReturnsFailure(
        string code,
        string name)
    {
        var id = Guid.NewGuid();

        var course = new Course(
            id,
            "ERS-1",
            "Stari naziv",
            "Stari opis");

        _repository
            .Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        var result = await _handler.HandleAsync(
            new UpdateCourseCommand(
                id,
                code,
                name,
                "Novi opis"));

        Assert.That(result.IsFailure, Is.True);

        Assert.That(
            result.Error,
            Is.EqualTo(UpdateCourseErrorCodes.InvalidCourseData));

        Assert.That(course.Code, Is.EqualTo("ERS-1"));
        Assert.That(course.Name, Is.EqualTo("Stari naziv"));

        _repository.Verify(
            r => r.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_ActiveOfferingAndChangedCode_IsRejected()
    {
        var id = Guid.NewGuid();

        var course = new Course(
            id,
            "ERS-1",
            "Stari naziv",
            "Stari opis");

        _repository
            .Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        _offerings
            .Setup(l => l.HasActiveOfferings(id))
            .Returns(true);

        var result = await _handler.HandleAsync(
            new UpdateCourseCommand(
                id,
                "ERS-2",
                "Novi naziv",
                "Novi opis"));

        Assert.That(
            result.Error,
            Is.EqualTo(UpdateCourseErrorCodes.CourseCodeLocked));

        Assert.That(course.Code, Is.EqualTo("ERS-1"));
        Assert.That(course.Name, Is.EqualTo("Stari naziv"));

        _repository.Verify(
            r => r.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_DuplicateCode_ReturnsFailure()
    {
        var id = Guid.NewGuid();

        var course = new Course(
            id,
            "ERS-1",
            "Stari naziv",
            "Stari opis");

        _repository
            .Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        _offerings
            .Setup(l => l.HasActiveOfferings(id))
            .Returns(false);

        _repository
            .Setup(r => r.UpdateAsync(course, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Duplikat oznake."));

        var result = await _handler.HandleAsync(
            new UpdateCourseCommand(
                id,
                "ERS-2",
                "Novi naziv",
                "Novi opis"));

        Assert.That(
            result.Error,
            Is.EqualTo(UpdateCourseErrorCodes.DuplicateCourseCode));
    }
}

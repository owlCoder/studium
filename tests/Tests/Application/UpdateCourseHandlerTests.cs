
using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Courses;
using Domain.Courses;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Courses;

[TestFixture]
public sealed class UpdateCourseHandlerTests
{
    private Mock<ICourseManagementRepository> _repositoryMock = null!;
    private Mock<ICourseOfferingLookup> _offeringLookupMock = null!;
    private UpdateCourseHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<ICourseManagementRepository>();
        _offeringLookupMock = new Mock<ICourseOfferingLookup>();
        _handler = new UpdateCourseHandler(_repositoryMock.Object, _offeringLookupMock.Object);

        _offeringLookupMock.Setup(x => x.HasOfferings(It.IsAny<Guid>())).Returns(false);
    }

    [Test]
    public async Task HandleAsync_ValidData_UpdatesCourse()
    {
        var courseId = Guid.NewGuid();
        var course = new Course(courseId, "ERS", "Stari naziv");

        _repositoryMock.Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>())).ReturnsAsync(course);
        _repositoryMock.Setup(x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var command = new UpdateCourseCommand(courseId, "ERS2", "Novi naziv", "Novi opis");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(course.Code, Is.EqualTo("ERS2"));
        Assert.That(course.Name, Is.EqualTo("Novi naziv"));
        Assert.That(course.Description, Is.EqualTo("Novi opis"));

        _repositoryMock.Verify(x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_CourseDoesNotExist_ReturnsFailure()
    {
        var courseId = Guid.NewGuid();

        _repositoryMock.Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>())).ReturnsAsync((Course?)null);

        var command = new UpdateCourseCommand(courseId, "ERS", "Novi naziv", "Opis");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_DuplicateCode_ReturnsFailure()
    {
        var courseId = Guid.NewGuid();
        var course = new Course(courseId, "ERS", "Naziv");

        _repositoryMock.Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>())).ReturnsAsync(course);
        _repositoryMock.Setup(x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("Predmet sa ovom oznakom već postoji."));

        var command = new UpdateCourseCommand(courseId, "OIB", "Novi naziv", "Opis");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsFailure, Is.True);
    }

    [Test]
    public async Task HandleAsync_AnyOfferingAndChangedCode_ReturnsFailure()
    {
        var courseId = Guid.NewGuid();
        var course = new Course(courseId, "ERS", "Naziv");

        _repositoryMock.Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>())).ReturnsAsync(course);
        _offeringLookupMock.Setup(x => x.HasOfferings(courseId)).Returns(true);

        var command = new UpdateCourseCommand(courseId, "ERS2", "Novi naziv", "Opis");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_SameCodeWithAnyOffering_UpdatesCourse()
    {
        var courseId = Guid.NewGuid();
        var course = new Course(courseId, "ERS", "Stari naziv");

        _repositoryMock.Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>())).ReturnsAsync(course);
        _offeringLookupMock.Setup(x => x.HasOfferings(courseId)).Returns(true);
        _repositoryMock.Setup(x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var command = new UpdateCourseCommand(courseId, "ERS", "Novi naziv", "Novi opis");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(course.Name, Is.EqualTo("Novi naziv"));
        Assert.That(course.Description, Is.EqualTo("Novi opis"));

        _repositoryMock.Verify(x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_EmptyCode_ReturnsFailure()
    {
        var courseId = Guid.NewGuid();
        var course = new Course(courseId, "ERS", "Naziv");

        _repositoryMock.Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>())).ReturnsAsync(course);

        var command = new UpdateCourseCommand(courseId, "", "Novi naziv", "Opis");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_EmptyName_ReturnsFailure()
    {
        var courseId = Guid.NewGuid();
        var course = new Course(courseId, "ERS", "Naziv");

        _repositoryMock.Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>())).ReturnsAsync(course);

        var command = new UpdateCourseCommand(courseId, "ERS", "", "Opis");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_CodeWithSpacesAndLowercase_NormalizesCode()
    {
        var courseId = Guid.NewGuid();
        var course = new Course(courseId, "ERS", "Naziv");

        _repositoryMock.Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>())).ReturnsAsync(course);
        _repositoryMock.Setup(x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var command = new UpdateCourseCommand(courseId, " ers2 ", "Novi naziv", "Opis");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(course.Code, Is.EqualTo("ERS2"));
    }
}

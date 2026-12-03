
using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Courses;
using Domain.Common;
using Domain.Courses;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Courses;

[TestFixture]
public sealed class UpdateCourseHandlerTests
{
    private Mock<ICourseRepository> _repositoryMock = null!;
    private Mock<ICourseOfferingLookup> _offeringLookupMock = null!;
    private UpdateCourseHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<ICourseRepository>();
        _offeringLookupMock = new Mock<ICourseOfferingLookup>();

        _handler = new UpdateCourseHandler(
            _repositoryMock.Object,
            _offeringLookupMock.Object);

        _offeringLookupMock
            .Setup(x => x.HasActiveOfferings(It.IsAny<Guid>()))
            .Returns(false);
    }

    [Test]
    public async Task HandleAsync_ValidData_UpdatesCourse()
    {
        var courseId = Guid.NewGuid();
        var course = new Course(courseId, "ERS", "Stari naziv");

        _repositoryMock
            .Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        _repositoryMock
            .Setup(x => x.ExistsByCodeAsync("ERS2", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _repositoryMock
            .Setup(x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var command = new UpdateCourseCommand(
            courseId, "ERS2", "Novi naziv", "Novi opis");

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(course.Code, Is.EqualTo("ERS2"));
        Assert.That(course.Name, Is.EqualTo("Novi naziv"));
        Assert.That(course.Description, Is.EqualTo("Novi opis"));

        _repositoryMock.Verify(
            x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task HandleAsync_CourseDoesNotExist_ReturnsFailure()
    {
        var courseId = Guid.NewGuid();

        _repositoryMock
            .Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Course?)null);

        var command = new UpdateCourseCommand(
            courseId, "ERS", "Novi naziv", "Opis");

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsFailure, Is.True);

        _repositoryMock.Verify(
            x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_DuplicateCode_ReturnsFailure()
    {
        var courseId = Guid.NewGuid();
        var course = new Course(courseId, "ERS", "Naziv");

        _repositoryMock
            .Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        _repositoryMock
            .Setup(x => x.ExistsByCodeAsync("OIB", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new UpdateCourseCommand(
            courseId, "OIB", "Novi naziv", "Opis");

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsFailure, Is.True);

        _repositoryMock.Verify(
            x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_ActiveOfferingsAndChangedCode_ReturnsFailure()
    {
        var courseId = Guid.NewGuid();
        var course = new Course(courseId, "ERS", "Naziv");

        _repositoryMock
            .Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        _repositoryMock
            .Setup(x => x.ExistsByCodeAsync("ERS2", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _offeringLookupMock
            .Setup(x => x.HasActiveOfferings(courseId))
            .Returns(true);

        var command = new UpdateCourseCommand(
            courseId, "ERS2", "Novi naziv", "Opis");

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsFailure, Is.True);

        _repositoryMock.Verify(
            x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_RepositoryUpdateFails_ReturnsFailure()
    {
        var courseId = Guid.NewGuid();
        var course = new Course(courseId, "ERS", "Naziv");

        _repositoryMock
            .Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        _repositoryMock
            .Setup(x => x.ExistsByCodeAsync("ERS2", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _repositoryMock
            .Setup(x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure("Predmet sa oznakom 'ERS2' već postoji."));

        var command = new UpdateCourseCommand(
            courseId, "ERS2", "Novi naziv", "Opis");

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsFailure, Is.True);
    }


    [Test]
    public async Task HandleAsync_SameCodeWithActiveOfferings_UpdatesCourse()
    {
        var courseId = Guid.NewGuid();
        var course = new Course(courseId, "ERS", "Stari naziv");

        _repositoryMock
            .Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        _offeringLookupMock
            .Setup(x => x.HasActiveOfferings(courseId))
            .Returns(true);

        _repositoryMock
            .Setup(x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var command = new UpdateCourseCommand(
            courseId, "ERS", "Novi naziv", "Novi opis");

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(course.Name, Is.EqualTo("Novi naziv"));
        Assert.That(course.Description, Is.EqualTo("Novi opis"));

        _repositoryMock.Verify(
            x => x.ExistsByCodeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_EmptyCode_ReturnsFailure()
    {
        var courseId = Guid.NewGuid();
        var course = new Course(courseId, "ERS", "Naziv");

        _repositoryMock
            .Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        var command = new UpdateCourseCommand(
            courseId, "", "Novi naziv", "Opis");

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsFailure, Is.True);

        _repositoryMock.Verify(
            x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_EmptyName_ReturnsFailure()
    {
        var courseId = Guid.NewGuid();
        var course = new Course(courseId, "ERS", "Naziv");

        _repositoryMock
            .Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        var command = new UpdateCourseCommand(
            courseId, "ERS", "", "Opis");

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsFailure, Is.True);

        _repositoryMock.Verify(
            x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_CodeWithSpacesAndLowercase_NormalizesCode()
    {
        var courseId = Guid.NewGuid();
        var course = new Course(courseId, "ERS", "Naziv");

        _repositoryMock
            .Setup(x => x.GetByIdAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        _repositoryMock
            .Setup(x => x.ExistsByCodeAsync("ERS2", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _repositoryMock
            .Setup(x => x.UpdateAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var command = new UpdateCourseCommand(
            courseId, " ers2 ", "Novi naziv", "Opis");

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(course.Code, Is.EqualTo("ERS2"));
    }

}

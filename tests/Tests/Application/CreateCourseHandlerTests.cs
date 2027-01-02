using Application.Courses;
using Domain.Common;
using Domain.Courses;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class CreateCourseHandlerTests
{
    [Test]
    public async Task HandleAsync_CreatesCourseWhenCodeDoesNotExist()
    {
        var command = new CreateCourseCommand(
            "ERS",
            "Elementi razvoja softvera",
            "Opis predmeta");

        var repository = new Mock<ICourseCreationRepository>();

        repository
            .Setup(x => x.TryExistsByCodeAsync(
                "ERS",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(false));

        repository
            .Setup(x => x.TryAddAsync(
                It.IsAny<Course>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var handler = new CreateCourseHandler(repository.Object);

        var result = await handler.HandleAsync(command);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Not.EqualTo(Guid.Empty));

        repository.Verify(
            x => x.TryExistsByCodeAsync(
                "ERS",
                It.IsAny<CancellationToken>()),
            Times.Once);

        repository.Verify(
            x => x.TryAddAsync(
                It.Is<Course>(course =>
                    course.Id == result.Value &&
                    course.Code == "ERS" &&
                    course.Name == "Elementi razvoja softvera" &&
                    course.Description == "Opis predmeta"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task HandleAsync_ReturnsFailureWhenCodeAlreadyExists()
    {
        var repository = new Mock<ICourseCreationRepository>();

        repository
            .Setup(x => x.TryExistsByCodeAsync(
                "ERS",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(true));

        var handler = new CreateCourseHandler(repository.Object);

        var result = await handler.HandleAsync(
            new CreateCourseCommand(
                "ERS",
                "Elementi razvoja softvera",
                "Opis predmeta"));

        Assert.That(result.IsFailure, Is.True);

        Assert.That(
            result.Error,
            Is.EqualTo(CreateCourseErrorCodes.DuplicateCourseCode));

        repository.Verify(
            x => x.TryAddAsync(
                It.IsAny<Course>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_NormalizesCourseCode()
    {
        var repository = new Mock<ICourseCreationRepository>();

        repository
            .Setup(x => x.TryExistsByCodeAsync(
                "ERS",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(false));

        repository
            .Setup(x => x.TryAddAsync(
                It.IsAny<Course>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var handler = new CreateCourseHandler(repository.Object);

        var result = await handler.HandleAsync(
            new CreateCourseCommand(
                "  ers  ",
                " Elementi razvoja softvera ",
                " Opis predmeta "));

        Assert.That(result.IsSuccess, Is.True);

        repository.Verify(
            x => x.TryExistsByCodeAsync(
                "ERS",
                It.IsAny<CancellationToken>()),
            Times.Once);

        repository.Verify(
            x => x.TryAddAsync(
                It.Is<Course>(course =>
                    course.Code == "ERS" &&
                    course.Name == "Elementi razvoja softvera" &&
                    course.Description == "Opis predmeta"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [TestCase("", "Valid name")]
    [TestCase("ERS", "")]
    [TestCase("ERS", "   ")]
    [TestCase("   ", "Valid name")]
    public async Task HandleAsync_ReturnsFailureWhenRequiredDataIsInvalid(
        string code,
        string name)
    {
        var repository = new Mock<ICourseCreationRepository>();

        var handler = new CreateCourseHandler(repository.Object);

        var result = await handler.HandleAsync(
            new CreateCourseCommand(code, name, ""));

        Assert.That(result.IsFailure, Is.True);

        Assert.That(
            result.Error,
            Is.EqualTo(CreateCourseErrorCodes.InvalidCourseData));

        Assert.That(result.Value, Is.EqualTo(Guid.Empty));

        repository.Verify(
            x => x.TryExistsByCodeAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        repository.Verify(
            x => x.TryAddAsync(
                It.IsAny<Course>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_ReturnsFailureWhenCommandIsMissing()
    {
        var handler = new CreateCourseHandler(
            new Mock<ICourseCreationRepository>().Object);

        var result = await handler.HandleAsync(null);

        Assert.That(result.IsFailure, Is.True);

        Assert.That(
            result.Error,
            Is.EqualTo(CreateCourseErrorCodes.InvalidCourseData));
    }

    [Test]
    public async Task HandleAsync_ReturnsFailureWhenRepositoryIsMissing()
    {
        var handler = new CreateCourseHandler(null);

        var result = await handler.HandleAsync(
            new CreateCourseCommand("ERS", "Predmet", ""));

        Assert.That(result.IsFailure, Is.True);

        Assert.That(
            result.Error,
            Is.EqualTo(CreateCourseErrorCodes.CourseStorageUnavailable));
    }

    [Test]
    public async Task HandleAsync_PropagatesRepositoryFailure()
    {
        var repository = new Mock<ICourseCreationRepository>();

        repository
            .Setup(x => x.TryExistsByCodeAsync(
                "ERS",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result<bool>.Failure(
                    CreateCourseErrorCodes.CourseStorageUnavailable,
                    false));

        var handler = new CreateCourseHandler(repository.Object);

        var result = await handler.HandleAsync(
            new CreateCourseCommand("ERS", "Predmet", ""));

        Assert.That(result.IsFailure, Is.True);

        Assert.That(
            result.Error,
            Is.EqualTo(CreateCourseErrorCodes.CourseStorageUnavailable));

        repository.Verify(
            x => x.TryAddAsync(
                It.IsAny<Course>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_ReturnsFailureWhenInsertIsRejected()
    {
        var repository = new Mock<ICourseCreationRepository>();

        repository
            .Setup(x => x.TryExistsByCodeAsync(
                "ERS",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<bool>.Success(false));

        repository
            .Setup(x => x.TryAddAsync(
                It.IsAny<Course>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Failure(
                    CreateCourseErrorCodes.CourseStorageUnavailable));

        var handler = new CreateCourseHandler(repository.Object);

        var result = await handler.HandleAsync(
            new CreateCourseCommand("ERS", "Predmet", ""));

        Assert.That(result.IsFailure, Is.True);

        Assert.That(
            result.Error,
            Is.EqualTo(CreateCourseErrorCodes.CourseStorageUnavailable));
    }

    [Test]
    public async Task HandleAsync_ReturnsFailureWhenRequestIsCancelled()
    {
        var repository = new Mock<ICourseCreationRepository>();

        using var source = new CancellationTokenSource();

        source.Cancel();

        var handler = new CreateCourseHandler(repository.Object);

        var result = await handler.HandleAsync(
            new CreateCourseCommand("ERS", "Predmet", ""),
            source.Token);

        Assert.That(result.IsFailure, Is.True);

        Assert.That(
            result.Error,
            Is.EqualTo(CreateCourseErrorCodes.RequestCancelled));

        repository.Verify(
            x => x.TryExistsByCodeAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}

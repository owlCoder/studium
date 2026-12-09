using Application.Courses;
using Domain.Courses;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class GetCourseHandlerTests
{
    private static Mock<ICourseReader> ReaderReturning(Guid id, Course? course)
    {
        var reader = new Mock<ICourseReader>();
        reader.Setup(x => x.FindByIdAsync(id, It.IsAny<CancellationToken>()))
              .ReturnsAsync(course);
        return reader;
    }

    [Test]
    public async Task HandleAsync_ReturnsDetails_WhenCourseExists()
    {
        var course = new Course(Guid.NewGuid(), "ERS", "Razvoj softvera", "Opis");
        var reader = ReaderReturning(course.Id, course);

        var result = await new GetCourseHandler(reader.Object).HandleAsync(course.Id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(result.Value!.Id, Is.EqualTo(course.Id));
            Assert.That(result.Value.Code, Is.EqualTo("ERS"));
            Assert.That(result.Value.Name, Is.EqualTo("Razvoj softvera"));
            Assert.That(result.Value.Description, Is.EqualTo("Opis"));
            Assert.That(result.Value.IsActive, Is.True);
        });
    }

    [Test]
    public async Task HandleAsync_Fails_WhenCourseDoesNotExist()
    {
        var id = Guid.NewGuid();
        var reader = ReaderReturning(id, null);

        var result = await new GetCourseHandler(reader.Object).HandleAsync(id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(CourseErrorCodes.CourseNotFound));
    }

    [Test]
    public async Task HandleAsync_ReturnsDeactivatedCourse_MarkedAsInactive()
    {
        var course = new Course(Guid.NewGuid(), "BP", "Baze podataka", "") { IsActive = false };
        var reader = ReaderReturning(course.Id, course);

        var result = await new GetCourseHandler(reader.Object).HandleAsync(course.Id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value!.IsActive, Is.False);
    }

    [Test]
    public async Task HandleAsync_Fails_WhenReaderThrows()
    {
        var reader = new Mock<ICourseReader>();
        reader.Setup(x => x.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
              .ThrowsAsync(new InvalidOperationException("Izvor podataka nije dostupan."));

        var result = await new GetCourseHandler(reader.Object).HandleAsync(Guid.NewGuid());

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(CourseErrorCodes.CoursesUnavailable));
    }

    [Test]
    public async Task HandleAsync_Fails_WhenRequestIsCancelled()
    {
        var reader = new Mock<ICourseReader>();
        reader.Setup(x => x.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
              .ThrowsAsync(new OperationCanceledException());
        using var source = new CancellationTokenSource();
        source.Cancel();

        var result = await new GetCourseHandler(reader.Object)
            .HandleAsync(Guid.NewGuid(), source.Token);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(CourseErrorCodes.RequestCancelled));
    }

    [Test]
    public async Task HandleAsync_AsksReaderForTheRequestedId_Once()
    {
        var course = new Course(Guid.NewGuid(), "ERS", "Razvoj softvera", "Opis");
        var reader = ReaderReturning(course.Id, course);

        await new GetCourseHandler(reader.Object).HandleAsync(course.Id);

        reader.Verify(
            x => x.FindByIdAsync(course.Id, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task HandleAsync_ReturnsEmptyDescription_WhenCourseHasNone()
    {
        var course = new Course(Guid.NewGuid(), "ERS", "Razvoj softvera");
        var reader = ReaderReturning(course.Id, course);

        var result = await new GetCourseHandler(reader.Object).HandleAsync(course.Id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value!.Description, Is.EqualTo(string.Empty));
    }

    [Test]
    public async Task HandleAsync_Fails_WhenIdIsEmpty()
    {
        var reader = ReaderReturning(Guid.Empty, null);

        var result = await new GetCourseHandler(reader.Object).HandleAsync(Guid.Empty);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(CourseErrorCodes.CourseNotFound));
    }

    [Test]
    public async Task HandleAsync_FailureHasNoValue()
    {
        var id = Guid.NewGuid();
        var reader = ReaderReturning(id, null);

        var result = await new GetCourseHandler(reader.Object).HandleAsync(id);

        Assert.That(result.Value, Is.Null);
    }

    [Test]
    public async Task HandleAsync_TreatsCancellationWithoutCancelledToken_AsUnavailable()
    {
        var reader = new Mock<ICourseReader>();
        reader.Setup(x => x.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
              .ThrowsAsync(new OperationCanceledException());

        var result = await new GetCourseHandler(reader.Object).HandleAsync(Guid.NewGuid());

        Assert.That(result.Error, Is.EqualTo(CourseErrorCodes.CoursesUnavailable));
    }

    [Test]
    public void ErrorCodes_AreDistinct()
    {
        var codes = new[]
        {
            CourseErrorCodes.CourseNotFound,
            CourseErrorCodes.QueryTooLong,
            CourseErrorCodes.CoursesUnavailable,
            CourseErrorCodes.RequestCancelled
        };

        Assert.That(codes, Is.Unique);
    }
}

using Application.Courses;
using Domain.Courses;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class GetCourseHandlerTests
{
    [Test]
    public async Task HandleAsync_ReturnsDetails_WhenCourseExists()
    {
        var course = new Course(Guid.NewGuid(), "ERS", "Razvoj softvera", "Opis");
        var reader = new Mock<ICourseReader>();
        reader.Setup(x => x.FindByIdAsync(course.Id, It.IsAny<CancellationToken>()))
              .ReturnsAsync(course);

        var result = await new GetCourseHandler(reader.Object).HandleAsync(course.Id);

        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result!.Id, Is.EqualTo(course.Id));
            Assert.That(result.Code, Is.EqualTo("ERS"));
            Assert.That(result.Name, Is.EqualTo("Razvoj softvera"));
            Assert.That(result.Description, Is.EqualTo("Opis"));
            Assert.That(result.IsActive, Is.True);
        });
    }

    [Test]
    public async Task HandleAsync_ReturnsNull_WhenCourseDoesNotExist()
    {
        var reader = new Mock<ICourseReader>();
        reader.Setup(x => x.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync((Course?)null);

        var result = await new GetCourseHandler(reader.Object).HandleAsync(Guid.NewGuid());

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task HandleAsync_ReturnsDeactivatedCourse_MarkedAsInactive()
    {
        var course = new Course(Guid.NewGuid(), "BP", "Baze podataka", "") { IsActive = false };
        var reader = new Mock<ICourseReader>();
        reader.Setup(x => x.FindByIdAsync(course.Id, It.IsAny<CancellationToken>()))
              .ReturnsAsync(course);

        var result = await new GetCourseHandler(reader.Object).HandleAsync(course.Id);

        Assert.That(result!.IsActive, Is.False);
    }

    [Test]
    public void HandleAsync_DoesNotSwallowReaderFailure()
    {
        var reader = new Mock<ICourseReader>();
        reader.Setup(x => x.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
              .ThrowsAsync(new InvalidOperationException("Izvor podataka nije dostupan."));

        var handler = new GetCourseHandler(reader.Object);

        Assert.That(
            async () => await handler.HandleAsync(Guid.NewGuid()),
            Throws.TypeOf<InvalidOperationException>());
    }
}


using System;
using System.Threading;
using System.Threading.Tasks;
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
    public async Task HandleAsync_ValidData_CreatesCourse()
    {
        var command = new CreateCourseCommand(
            "ERS", "Elementi razvoja softvera", "Opis predmeta");

        var repository = new Mock<ICourseRepository>();

        repository.Setup(x => x.ExistsByCodeAsync("ERS", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        repository.Setup(x => x.AddAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var handler = new CreateCourseHandler(repository.Object);

        var result = await handler.HandleAsync(command);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Not.EqualTo(Guid.Empty));

        repository.Verify(x => x.AddAsync(
            It.Is<Course>(c =>
                c.Id == result.Value &&
                c.Code == "ERS" &&
                c.Name == "Elementi razvoja softvera"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_DuplicateCode_ReturnsFailure()
    {
        var command = new CreateCourseCommand("ERS", "Elementi razvoja softvera", "");

        var repository = new Mock<ICourseRepository>();

        repository.Setup(x => x.ExistsByCodeAsync("ERS", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new CreateCourseHandler(repository.Object);

        var result = await handler.HandleAsync(command);

        Assert.That(result.IsFailure, Is.True);

        repository.Verify(x => x.AddAsync(
            It.IsAny<Course>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_NormalizesCourseCode()
    {
        var command = new CreateCourseCommand("  ers  ", "Elementi razvoja softvera", "");

        var repository = new Mock<ICourseRepository>();

        repository.Setup(x => x.ExistsByCodeAsync("ERS", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        repository.Setup(x => x.AddAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var handler = new CreateCourseHandler(repository.Object);

        var result = await handler.HandleAsync(command);

        Assert.That(result.IsSuccess, Is.True);

        repository.Verify(x => x.ExistsByCodeAsync(
            "ERS", It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestCase("", "Valid name")]
    [TestCase("ERS", "")]
    [TestCase("ERS", "   ")]
    public async Task HandleAsync_InvalidRequiredData_ReturnsFailure(string code, string name)
    {
        var command = new CreateCourseCommand(code, name, "");

        var repository = new Mock<ICourseRepository>();
        var handler = new CreateCourseHandler(repository.Object);

        var result = await handler.HandleAsync(command);

        Assert.That(result.IsFailure, Is.True);

        repository.Verify(x => x.ExistsByCodeAsync(
            It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);

        repository.Verify(x => x.AddAsync(
            It.IsAny<Course>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_RepositoryAddFails_ReturnsFailure()
    {
        var command = new CreateCourseCommand("ERS", "Elementi razvoja softvera", "");

        var repository = new Mock<ICourseRepository>();

        repository.Setup(x => x.ExistsByCodeAsync("ERS", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        repository.Setup(x => x.AddAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure("Greška pri čuvanju predmeta."));

        var handler = new CreateCourseHandler(repository.Object);

        var result = await handler.HandleAsync(command);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Greška pri čuvanju predmeta."));
    }
}

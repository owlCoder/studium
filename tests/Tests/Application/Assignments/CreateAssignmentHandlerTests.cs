
using Application.Assignments;
using Domain.Results;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Assignments;

[TestFixture]
public class CreateAssignmentHandlerTests
{
    private static CreateAssignmentCommand ValidCommand()
    {
        return new CreateAssignmentCommand(
            Guid.NewGuid(),
            "Domaci zadatak 1",
            "Opis zadatka",
            "Uputstvo za izradu",
            DateTimeOffset.UtcNow.AddDays(7));
    }

    [Test]
    public async Task ValidCommand_ShouldBePassedToDraftWriter()
    {
        var command = ValidCommand();

        var access = new Mock<IAssignmentCreationAccess>();
        access.Setup(x => x.CanCreateAsync(
                command.CourseOfferingId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var writer = new Mock<IAssignmentDraftWriter>();
        writer.Setup(x => x.SaveAsync(
                It.IsAny<Guid>(),
                It.IsAny<CreateAssignmentCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var handler = new CreateAssignmentHandler(
            access.Object, writer.Object);

        var result = await handler.HandleAsync(command);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Not.EqualTo(Guid.Empty));

        writer.Verify(x => x.SaveAsync(
            result.Value,
            command,
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task EmptyTitle_ShouldNotBeSaved()
    {
        var command = ValidCommand() with { Title = " " };

        var access = new Mock<IAssignmentCreationAccess>();
        var writer = new Mock<IAssignmentDraftWriter>();

        var handler = new CreateAssignmentHandler(
            access.Object, writer.Object);

        var result = await handler.HandleAsync(command);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("MissingAssignmentTitle"));

        writer.Verify(x => x.SaveAsync(
            It.IsAny<Guid>(),
            It.IsAny<CreateAssignmentCommand>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task EmptyOfferingId_ShouldBeRejected()
    {
        var command = ValidCommand() with
        {
            CourseOfferingId = Guid.Empty
        };

        var access = new Mock<IAssignmentCreationAccess>();
        var writer = new Mock<IAssignmentDraftWriter>();

        var handler = new CreateAssignmentHandler(
            access.Object, writer.Object);

        var result = await handler.HandleAsync(command);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("InvalidCourseOfferingId"));

        access.Verify(x => x.CanCreateAsync(
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UnauthorizedUser_ShouldNotSaveDraft()
    {
        var command = ValidCommand();

        var access = new Mock<IAssignmentCreationAccess>();
        access.Setup(x => x.CanCreateAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var writer = new Mock<IAssignmentDraftWriter>();

        var handler = new CreateAssignmentHandler(
            access.Object, writer.Object);

        var result = await handler.HandleAsync(command);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("AssignmentCreationForbidden"));

        writer.Verify(x => x.SaveAsync(
            It.IsAny<Guid>(),
            It.IsAny<CreateAssignmentCommand>(),
            It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task MissingCommand_ShouldNotCheckAccessOrWrite()
    {
        var access = new Mock<IAssignmentCreationAccess>(MockBehavior.Strict);
        var writer = new Mock<IAssignmentDraftWriter>(MockBehavior.Strict);
        var handler = new CreateAssignmentHandler(access.Object, writer.Object);

        var result = await handler.HandleAsync(null);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("MissingCommand"));
        access.VerifyNoOtherCalls();
        writer.VerifyNoOtherCalls();
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Cancellation_ShouldNotReachDraftWriter(bool alreadyCanceled)
    {
        var command = ValidCommand();
        using var cancellation = new CancellationTokenSource();
        var access = new Mock<IAssignmentCreationAccess>(MockBehavior.Strict);
        access.Setup(x => x.CanCreateAsync(command.CourseOfferingId, cancellation.Token))
            .Callback(() => cancellation.Cancel())
            .ReturnsAsync(true);
        var writer = new Mock<IAssignmentDraftWriter>(MockBehavior.Strict);
        var handler = new CreateAssignmentHandler(access.Object, writer.Object);
        if (alreadyCanceled)
            cancellation.Cancel();

        var result = await handler.HandleAsync(command, cancellation.Token);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("AssignmentCreationCanceled"));
        access.Verify(x => x.CanCreateAsync(command.CourseOfferingId, cancellation.Token),
            alreadyCanceled ? Times.Never() : Times.Once());
        writer.VerifyNoOtherCalls();
    }

    [Test]
    public async Task MissingDependency_ReturnsFailure()
    {
        var writer = new Mock<IAssignmentDraftWriter>(MockBehavior.Strict);
        var handler = new CreateAssignmentHandler(null, writer.Object);

        var result = await handler.HandleAsync(ValidCommand());

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("AssignmentCreationUnavailable"));
        writer.VerifyNoOtherCalls();
    }

    [Test]
    public async Task FailedSaving_ShouldNotReturnSuccess()
    {
        var command = ValidCommand();

        var access = new Mock<IAssignmentCreationAccess>();
        access.Setup(x => x.CanCreateAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var writer = new Mock<IAssignmentDraftWriter>();
        writer.Setup(x => x.SaveAsync(
                It.IsAny<Guid>(),
                It.IsAny<CreateAssignmentCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(new("DraftWriteFailed", "Cuvanje nije uspelo.")));

        var handler = new CreateAssignmentHandler(
            access.Object, writer.Object);

        var result = await handler.HandleAsync(command);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("DraftWriteFailed"));
        Assert.That(result.Error?.Message, Is.EqualTo("Cuvanje nije uspelo."));
    }
}

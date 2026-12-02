
using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;
using Application.Users;
using Domain.Users;

namespace Tests.Application;

[TestFixture]
public sealed class CreateUserHandlerTests
{
    [Test]
    public async Task HandleAsync_CreatesUserWhenUsernameDoesNotExist()
    {
        var command = new CreateUserCommand(
            "Ana",
            "Petrović",
            "ana.petrovic",
            UserRole.Student);

        var repository = new Mock<IUserRepository>();

        repository.Setup(x => x.GetByUsernameAsync(
                "ana.petrovic",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        repository.Setup(x => x.AddAsync(
                It.IsAny<User>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new CreateUserHandler(repository.Object);

        var result = await handler.HandleAsync(command);

        Assert.That(result, Is.Not.EqualTo(Guid.Empty));

        repository.Verify(x => x.GetByUsernameAsync(
            "ana.petrovic",
            It.IsAny<CancellationToken>()), Times.Once);

        repository.Verify(x => x.AddAsync(
            It.Is<User>(u =>
                u.Id == result &&
                u.FirstName == "Ana" &&
                u.LastName == "Petrović" &&
                u.Username == "ana.petrovic" &&
                u.Role == UserRole.Student),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void HandleAsync_ThrowsExceptionWhenUsernameAlreadyExists()
    {
        var command = new CreateUserCommand(
            "Ana",
            "Petrović",
            "ana.petrovic",
            UserRole.Student);

        var existingUser = new User(
            Guid.NewGuid(),
            "Druga",
            "Osoba",
            "ana.petrovic",
            UserRole.Student);

        var repository = new Mock<IUserRepository>();

        repository.Setup(x => x.GetByUsernameAsync(
                "ana.petrovic",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);

        var handler = new CreateUserHandler(repository.Object);

        Assert.ThrowsAsync<InvalidOperationException>(
            async () => await handler.HandleAsync(command));

        repository.Verify(x => x.AddAsync(
            It.IsAny<User>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_NormalizesUsername()
    {
        var command = new CreateUserCommand(
            "Ana",
            "Petrović",
            "  ANA.PETROVIC  ",
            UserRole.Student);

        var repository = new Mock<IUserRepository>();

        repository.Setup(x => x.GetByUsernameAsync(
                "ana.petrovic",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        repository.Setup(x => x.AddAsync(
                It.IsAny<User>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new CreateUserHandler(repository.Object);

        await handler.HandleAsync(command);

        repository.Verify(x => x.GetByUsernameAsync(
            "ana.petrovic",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestCase("", "Petrović", "ana")]
    [TestCase("Ana", "", "ana")]
    [TestCase("Ana", "Petrović", "")]
    [TestCase("   ", "Petrović", "ana")]
    public async Task HandleAsync_ThrowsExceptionWhenRequiredDataIsInvalid(
        string firstName,
        string lastName,
        string username)
    {
        var command = new CreateUserCommand(
            firstName,
            lastName,
            username,
            UserRole.Student);

        var repository = new Mock<IUserRepository>();
        var handler = new CreateUserHandler(repository.Object);

        Assert.ThrowsAsync<ArgumentException>(
            async () => await handler.HandleAsync(command));

        repository.Verify(x => x.GetByUsernameAsync(
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);

        repository.Verify(x => x.AddAsync(
            It.IsAny<User>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }
}

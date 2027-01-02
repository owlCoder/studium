using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Users;
using Domain.Users;
using Infrastructure.Users;
using Moq;
using NUnit.Framework;

namespace Tests.Users;

[TestFixture]
public sealed class DeactivateUserHandlerTests
{
    private static User NewUser(
        string username,
        UserRole role = UserRole.Student)
    {
        return new User(
            Guid.NewGuid(),
            "Ime",
            "Prezime",
            username,
            role);
    }

    [Test]
    public async Task HandleAsync_ActiveAdminDeactivatesStudent()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var student = NewUser("student");

        var repository = new InMemoryUserRepository(
            new[] { admin, student });

        var handler = new DeactivateUserHandler(
            repository,
            new AdministratorGuard(repository));

        var result = await handler.HandleAsync(admin.Id, student.Id);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(student.Status, Is.EqualTo(UserStatus.Inactive));
            Assert.That(student.IsActive, Is.False);
        });
    }

    [Test]
    public async Task HandleAsync_UnknownActor_ReturnsFailure()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var student = NewUser("student");

        var repository = new InMemoryUserRepository(
            new[] { admin, student });

        var handler = new DeactivateUserHandler(
            repository,
            new AdministratorGuard(repository));

        var result = await handler.HandleAsync(Guid.NewGuid(), student.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(
            result.Error,
            Is.EqualTo(UserErrors.ActorNotAuthenticated));

        Assert.That(student.IsActive, Is.True);
    }

    [Test]
    public async Task HandleAsync_StudentActor_ReturnsFailure()
    {
        var student = NewUser("student");
        var anotherStudent = NewUser("another.student");

        var repository = new InMemoryUserRepository(
            new[] { student, anotherStudent });

        var handler = new DeactivateUserHandler(
            repository,
            new AdministratorGuard(repository));

        var result = await handler.HandleAsync(
            student.Id,
            anotherStudent.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(
            result.Error,
            Is.EqualTo(UserErrors.ActorNotAuthorized));

        Assert.That(anotherStudent.IsActive, Is.True);
    }

    [Test]
    public async Task HandleAsync_UnknownTarget_ReturnsFailure()
    {
        var admin = NewUser("admin", UserRole.Administrator);

        var repository = new InMemoryUserRepository(new[] { admin });

        var handler = new DeactivateUserHandler(
            repository,
            new AdministratorGuard(repository));

        var result = await handler.HandleAsync(
            admin.Id,
            Guid.NewGuid());

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(UserErrors.UserNotFound));
    }

    [Test]
    public async Task HandleAsync_LastActiveAdmin_ReturnsFailure()
    {
        var admin = NewUser("admin", UserRole.Administrator);

        var repository = new InMemoryUserRepository(new[] { admin });

        var handler = new DeactivateUserHandler(
            repository,
            new AdministratorGuard(repository));

        var result = await handler.HandleAsync(admin.Id, admin.Id);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(
                result.Error,
                Is.EqualTo(UserErrors.LastActiveAdministrator));

            Assert.That(admin.IsActive, Is.True);
        });
    }

    [Test]
    public async Task HandleAsync_AlreadyInactiveUser_ReturnsFailure()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var student = NewUser("student");

        student.TryDeactivate();

        var repository = new InMemoryUserRepository(
            new[] { admin, student });

        var handler = new DeactivateUserHandler(
            repository,
            new AdministratorGuard(repository));

        var result = await handler.HandleAsync(admin.Id, student.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(
            result.Error,
            Is.EqualTo(UserErrors.UserAlreadyInactive));
    }

    [Test]
    public async Task HandleAsync_EmptyTargetUserId_ReturnsFailure()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var repository = new InMemoryUserRepository(new[] { admin });

        var handler = new DeactivateUserHandler(
            repository,
            new AdministratorGuard(repository));

        var result = await handler.HandleAsync(admin.Id, Guid.Empty);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(UserErrors.InvalidTargetUserId));
    }

    [Test]
    public async Task HandleAsync_InactiveAdminActor_ReturnsFailureAndDoesNotCallTryDeactivate()
    {
        var inactiveAdmin = NewUser("admin.old", UserRole.Administrator);
        inactiveAdmin.TryDeactivate();
        var studentId = Guid.NewGuid();

        var repositoryMock = new Mock<IUserRepository>(MockBehavior.Strict);
        repositoryMock
            .Setup(repo => repo.GetByIdAsync(inactiveAdmin.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inactiveAdmin);

        var handler = new DeactivateUserHandler(
            repositoryMock.Object,
            new AdministratorGuard(repositoryMock.Object));

        var result = await handler.HandleAsync(inactiveAdmin.Id, studentId);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(UserErrors.ActorNotAuthorized));
        repositoryMock.Verify(
            repo => repo.TryDeactivateAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_CancelledToken_ReturnsRequestCancelled()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var student = NewUser("student");

        var repository = new InMemoryUserRepository(
            new[] { admin, student });

        var handler = new DeactivateUserHandler(
            repository,
            new AdministratorGuard(repository));

        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        var result = await handler.HandleAsync(
            admin.Id,
            student.Id,
            cancellationTokenSource.Token);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error, Is.EqualTo(UserErrors.RequestCancelled));
            Assert.That(student.IsActive, Is.True);
        });
    }

    [Test]
    public async Task HandleAsync_TwoActiveAdmins_DeactivatesTargetAdmin()
    {
        var admin1 = NewUser("admin1", UserRole.Administrator);
        var admin2 = NewUser("admin2", UserRole.Administrator);

        var repository = new InMemoryUserRepository(
            new[] { admin1, admin2 });

        var handler = new DeactivateUserHandler(
            repository,
            new AdministratorGuard(repository));

        var result = await handler.HandleAsync(admin1.Id, admin2.Id);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(admin1.IsActive, Is.True);
            Assert.That(admin2.IsActive, Is.False);
        });
    }
}

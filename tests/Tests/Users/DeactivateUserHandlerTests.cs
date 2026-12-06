using System;
using System.Threading.Tasks;
using Application.Users;
using Domain.Users;
using Infrastructure.Users;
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
}
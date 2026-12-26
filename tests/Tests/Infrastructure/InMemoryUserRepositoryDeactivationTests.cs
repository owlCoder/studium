using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Domain.Users;
using Infrastructure.Users;
using NUnit.Framework;

namespace Tests.Infrastructure;

[TestFixture]
public sealed class InMemoryUserRepositoryDeactivationTests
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
    public async Task TryDeactivateAsync_ActiveAdministrator_DeactivatesStudent()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var student = NewUser("student");

        var repository = new InMemoryUserRepository(
            new[] { admin, student });

        var result = await repository.TryDeactivateAsync(
            admin.Id,
            student.Id);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(student.Status, Is.EqualTo(UserStatus.Inactive));
            Assert.That(student.IsActive, Is.False);
        });
    }

    [Test]
    public async Task TryDeactivateAsync_UnknownActor_ReturnsActorNotAuthenticated()
    {
        var student = NewUser("student");
        var repository = new InMemoryUserRepository(new[] { student });

        var result = await repository.TryDeactivateAsync(
            Guid.NewGuid(),
            student.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(
            result.Error,
            Is.EqualTo(UserErrors.ActorNotAuthenticated));
    }

    [Test]
    public async Task TryDeactivateAsync_NonAdministrator_ReturnsActorNotAuthorized()
    {
        var student = NewUser("student");
        var anotherStudent = NewUser("another.student");

        var repository = new InMemoryUserRepository(
            new[] { student, anotherStudent });

        var result = await repository.TryDeactivateAsync(
            student.Id,
            anotherStudent.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(
            result.Error,
            Is.EqualTo(UserErrors.ActorNotAuthorized));

        Assert.That(anotherStudent.IsActive, Is.True);
    }

    [Test]
    public async Task TryDeactivateAsync_UnknownTarget_ReturnsUserNotFound()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var repository = new InMemoryUserRepository(new[] { admin });

        var result = await repository.TryDeactivateAsync(
            admin.Id,
            Guid.NewGuid());

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(UserErrors.UserNotFound));
    }

    [Test]
    public async Task TryDeactivateAsync_AlreadyInactiveTarget_ReturnsFailure()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var student = NewUser("student");

        student.TryDeactivate();

        var repository = new InMemoryUserRepository(
            new[] { admin, student });

        var result = await repository.TryDeactivateAsync(
            admin.Id,
            student.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(
            result.Error,
            Is.EqualTo(UserErrors.UserAlreadyInactive));
    }

    [Test]
    public async Task TryDeactivateAsync_LastActiveAdministrator_IsNotDeactivated()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var repository = new InMemoryUserRepository(new[] { admin });

        var result = await repository.TryDeactivateAsync(
            admin.Id,
            admin.Id);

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
    public async Task TryDeactivateAsync_TwoConcurrentAdministrators_LeavesOneActive()
    {
        var admin1 = NewUser("admin1", UserRole.Administrator);
        var admin2 = NewUser("admin2", UserRole.Administrator);

        var repository = new InMemoryUserRepository(
            new[] { admin1, admin2 });

        var firstTask = Task.Run(() =>
            repository.TryDeactivateAsync(admin1.Id, admin2.Id));

        var secondTask = Task.Run(() =>
            repository.TryDeactivateAsync(admin2.Id, admin1.Id));

        var results = await Task.WhenAll(firstTask, secondTask);

        var activeAdminCount = new[] { admin1, admin2 }
            .Count(user => user.Role == UserRole.Administrator && user.IsActive);

        Assert.Multiple(() =>
        {
            Assert.That(
                results.Count(result => result.IsSuccess),
                Is.EqualTo(1));

            Assert.That(activeAdminCount, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task TryDeactivateAsync_CancelledOperation_ReturnsRequestCancelledFailure()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var student = NewUser("student");

        var repository = new InMemoryUserRepository(
            new[] { admin, student });

        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        var result = await repository.TryDeactivateAsync(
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
    public async Task TryDeactivateAsync_EmptyActorId_ReturnsActorNotAuthenticated()
    {
        var student = NewUser("student");
        var repository = new InMemoryUserRepository(new[] { student });

        var result = await repository.TryDeactivateAsync(
            Guid.Empty,
            student.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(UserErrors.ActorNotAuthenticated));
        Assert.That(student.IsActive, Is.True);
    }

    [Test]
    public async Task TryDeactivateAsync_InactiveAdministratorActor_ReturnsActorNotAuthorized()
    {
        var inactiveAdmin = NewUser("admin.old", UserRole.Administrator);
        inactiveAdmin.TryDeactivate();
        var student = NewUser("student");

        var repository = new InMemoryUserRepository(
            new[] { inactiveAdmin, student });

        var result = await repository.TryDeactivateAsync(
            inactiveAdmin.Id,
            student.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(UserErrors.ActorNotAuthorized));
        Assert.That(student.IsActive, Is.True);
    }

    [Test]
    public async Task TryDeactivateAsync_EmptyTargetUserId_ReturnsInvalidTargetUserId()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var repository = new InMemoryUserRepository(new[] { admin });

        var result = await repository.TryDeactivateAsync(
            admin.Id,
            Guid.Empty);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(UserErrors.InvalidTargetUserId));
    }

    [Test]
    public async Task TryDeactivateAsync_TwoActiveAdmins_DeactivatesTargetAdmin()
    {
        var admin1 = NewUser("admin1", UserRole.Administrator);
        var admin2 = NewUser("admin2", UserRole.Administrator);

        var repository = new InMemoryUserRepository(
            new[] { admin1, admin2 });

        var result = await repository.TryDeactivateAsync(
            admin1.Id,
            admin2.Id);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(admin1.IsActive, Is.True);
            Assert.That(admin2.IsActive, Is.False);
        });
    }

    [Test]
    public async Task TryDeactivateAsync_OnlyActiveAdminWithInactiveAdminPresent_ReturnsLastActiveAdministrator()
    {
        var activeAdmin = NewUser("admin.active", UserRole.Administrator);
        var inactiveAdmin = NewUser("admin.inactive", UserRole.Administrator);
        inactiveAdmin.TryDeactivate();

        var repository = new InMemoryUserRepository(
            new[] { activeAdmin, inactiveAdmin });

        var result = await repository.TryDeactivateAsync(
            activeAdmin.Id,
            activeAdmin.Id);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error, Is.EqualTo(UserErrors.LastActiveAdministrator));
            Assert.That(activeAdmin.IsActive, Is.True);
        });
    }
}

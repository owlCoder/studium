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
    public void TryDeactivateAsync_CancelledOperation_ThrowsCancellationSignal()
    {
        var admin = NewUser("admin", UserRole.Administrator);
        var student = NewUser("student");

        var repository = new InMemoryUserRepository(
            new[] { admin, student });

        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await repository.TryDeactivateAsync(
                admin.Id,
                student.Id,
                cancellationTokenSource.Token));
    }
}
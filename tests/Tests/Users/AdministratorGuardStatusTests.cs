using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Users;
using Domain.Users;
using Infrastructure.Users;
using NUnit.Framework;

namespace Tests.Users;

[TestFixture]
public sealed class AdministratorGuardStatusTests
{
    [Test]
    public async Task AuthorizeAdministratorAsync_ActiveAdmin_ReturnsSuccess()
    {
        var admin = new User(
            Guid.NewGuid(),
            "Admin",
            "Glavni",
            "admin",
            UserRole.Administrator);

        var repository = new InMemoryUserRepository(new[] { admin });
        var guard = new AdministratorGuard(repository);

        var result = await guard.AuthorizeAdministratorAsync(admin.Id);

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public async Task AuthorizeAdministratorAsync_UnknownActor_ReturnsUnauthenticated()
    {
        var guard = new AdministratorGuard(
            new InMemoryUserRepository());

        var result = await guard.AuthorizeAdministratorAsync(Guid.NewGuid());

        Assert.That(result.IsFailure, Is.True);
        Assert.That(
            result.Error,
            Is.EqualTo(UserErrors.ActorNotAuthenticated));
    }

    [Test]
    public async Task AuthorizeAdministratorAsync_EmptyActor_ReturnsUnauthenticated()
    {
        var guard = new AdministratorGuard(
            new InMemoryUserRepository());

        var result = await guard.AuthorizeAdministratorAsync(Guid.Empty);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(
            result.Error,
            Is.EqualTo(UserErrors.ActorNotAuthenticated));
    }

    [Test]
    public async Task AuthorizeAdministratorAsync_Student_ReturnsUnauthorized()
    {
        var student = new User(
            Guid.NewGuid(),
            "Pera",
            "Peric",
            "pera",
            UserRole.Student);

        var guard = new AdministratorGuard(
            new InMemoryUserRepository(new[] { student }));

        var result = await guard.AuthorizeAdministratorAsync(student.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(
            result.Error,
            Is.EqualTo(UserErrors.ActorNotAuthorized));
    }

    [Test]
    public async Task AuthorizeAdministratorAsync_InactiveAdmin_ReturnsUnauthorized()
    {
        var admin = new User(
            Guid.NewGuid(),
            "Admin",
            "Stari",
            "admin.old",
            UserRole.Administrator);

        admin.TryDeactivate();

        var guard = new AdministratorGuard(
            new InMemoryUserRepository(new[] { admin }));

        var result = await guard.AuthorizeAdministratorAsync(admin.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(
            result.Error,
            Is.EqualTo(UserErrors.ActorNotAuthorized));
    }

    [Test]
    public async Task AuthorizeAdministratorAsync_CancelledToken_ReturnsRequestCancelled()
    {
        var admin = new User(
            Guid.NewGuid(),
            "Admin",
            "Glavni",
            "admin",
            UserRole.Administrator);

        var guard = new AdministratorGuard(
            new InMemoryUserRepository(new[] { admin }));

        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        var result = await guard.AuthorizeAdministratorAsync(
            admin.Id,
            cancellationTokenSource.Token);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(UserErrors.RequestCancelled));
    }
}

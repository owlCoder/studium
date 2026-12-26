using System;
using System.Threading.Tasks;
using Domain.Users;
using Infrastructure.Identity;
using Infrastructure.Users;
using NUnit.Framework;

namespace Tests.Infrastructure.Identity;

[TestFixture]
public sealed class InMemoryAccountStatusReaderUserRepositoryTests
{
    [Test]
    public async Task IsActiveAsync_RequiresBothActivationAndActiveStatus()
    {
        var now = new DateTimeOffset(2026, 12, 10, 1, 0, 0, TimeSpan.Zero);

        var admin = new User(
            Guid.NewGuid(),
            "Admin",
            "Glavni",
            "admin",
            UserRole.Administrator);
        admin.Activate(now);

        var student = new User(
            Guid.NewGuid(),
            "Pera",
            "Peric",
            "student",
            UserRole.Student);

        var repository = new InMemoryUserRepository(
            new[] { admin, student });

        var reader = new JsonAccountStatusReader(IdentityTestFiles.NewPath(), repository);

        // Novi korisnik je podrazumevano Active, ali još nije aktiviran kodom.
        Assert.That(await reader.IsActiveAsync(student.Id), Is.False);

        student.Activate(now);
        Assert.That(await reader.IsActiveAsync(student.Id), Is.True);

        var deactivation = await repository.TryDeactivateAsync(
            admin.Id,
            student.Id);

        Assert.That(deactivation.IsSuccess, Is.True);
        Assert.That(await reader.IsActiveAsync(student.Id), Is.False);
    }

    [Test]
    public async Task IsActiveAsync_ReaderActivateCannotBypassUnactivatedRepositoryUser()
    {
        var now = new DateTimeOffset(2026, 12, 10, 1, 0, 0, TimeSpan.Zero);

        var student = new User(
            Guid.NewGuid(),
            "Mika",
            "Mikic",
            "mika",
            UserRole.Student);

        var repository = new InMemoryUserRepository(new[] { student });
        var reader = new JsonAccountStatusReader(IdentityTestFiles.NewPath(), repository);

        reader.Activate(student.Id);
        Assert.That(await reader.IsActiveAsync(student.Id), Is.False);

        student.Activate(now);
        Assert.That(await reader.IsActiveAsync(student.Id), Is.True);
    }
}

using System;
using System.Threading.Tasks;
using Application.Users;
using Domain.Users;
using Infrastructure.Identity;
using Infrastructure.Users;
using NUnit.Framework;

namespace Tests.Infrastructure.Identity;

[TestFixture]
public sealed class InMemoryAccountStatusReaderUserRepositoryTests
{
    [Test]
    public async Task IsActiveAsync_UsesStatusFromUserRepository()
    {
        var admin = new User(
            Guid.NewGuid(),
            "Admin",
            "Glavni",
            "admin",
            UserRole.Administrator);

        var student = new User(
            Guid.NewGuid(),
            "Pera",
            "Peric",
            "student",
            UserRole.Student);

        var repository = new InMemoryUserRepository(
            new[] { admin, student });

        var reader = new InMemoryAccountStatusReader(repository);

        Assert.That(await reader.IsActiveAsync(student.Id), Is.True);

        var deactivation = await repository.TryDeactivateAsync(
            admin.Id,
            student.Id);

        Assert.That(deactivation.IsSuccess, Is.True);
        Assert.That(await reader.IsActiveAsync(student.Id), Is.False);
    }
}
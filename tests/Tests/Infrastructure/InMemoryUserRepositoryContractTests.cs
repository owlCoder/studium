using Domain.Users;
using Infrastructure.Users;
using NUnit.Framework;

namespace Tests.Infrastructure;

public class InMemoryUserRepositoryContractTests
{
    private static User NewUser(string username, Guid? id = null) =>
        new(id ?? Guid.NewGuid(), "Ime", "Prezime", username, UserRole.Student);

    [Test]
    public async Task GetByIdAsync_UnknownId_ReturnsNull()
    {
        var repo = new InMemoryUserRepository();

        Assert.That(await repo.GetByIdAsync(Guid.NewGuid()), Is.Null);
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task GetByUsernameAsync_BlankUsername_ReturnsNull(string username)
    {
        var repo = new InMemoryUserRepository();
        await repo.AddAsync(NewUser("marko"));

        Assert.That(await repo.GetByUsernameAsync(username), Is.Null);
    }

    [Test]
    public async Task AddAsync_DuplicateId_ReturnsUserIdTaken()
    {
        var repo = new InMemoryUserRepository();
        var id = Guid.NewGuid();
        await repo.AddAsync(NewUser("marko", id));

        var result = await repo.AddAsync(NewUser("petar", id));

        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.UserIdTaken));
    }

    [Test]
    public async Task UpdateAsync_UnknownUser_ReturnsUserNotFound()
    {
        var repo = new InMemoryUserRepository();

        var result = await repo.UpdateAsync(NewUser("marko"));

        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.UserNotFound));
    }

    [Test]
    public async Task UpdateAsync_ExistingUser_StillFoundByUsernameAndId()
    {
        var repo = new InMemoryUserRepository();
        var user = NewUser("marko");
        await repo.AddAsync(user);

        var result = await repo.UpdateAsync(user);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await repo.GetByIdAsync(user.Id), Is.EqualTo(user));
        Assert.That(await repo.GetByUsernameAsync("marko"), Is.EqualTo(user));
    }

    [Test]
    public async Task Constructor_SkipsDuplicateUsernamesInSeed_FirstOneWins()
    {
        var first = NewUser("marko");
        var second = NewUser("MARKO");

        var repo = new InMemoryUserRepository(new[] { first, second });

        Assert.That(await repo.GetByUsernameAsync("marko"), Is.EqualTo(first));
        Assert.That(await repo.GetByIdAsync(second.Id), Is.Null);
    }
}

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
    public async Task AddAsync_DuplicateId_Throws()
    {
        var repo = new InMemoryUserRepository();
        var id = Guid.NewGuid();
        await repo.AddAsync(NewUser("marko", id));

        Assert.ThrowsAsync<InvalidOperationException>(
            () => repo.AddAsync(NewUser("petar", id)));
    }

    [Test]
    public void UpdateAsync_UnknownUser_Throws()
    {
        var repo = new InMemoryUserRepository();

        Assert.ThrowsAsync<InvalidOperationException>(
            () => repo.UpdateAsync(NewUser("marko")));
    }

    [Test]
    public async Task UpdateAsync_ExistingUser_StillFoundByUsernameAndId()
    {
        var repo = new InMemoryUserRepository();
        var user = NewUser("marko");
        await repo.AddAsync(user);

        await repo.UpdateAsync(user);

        Assert.That(await repo.GetByIdAsync(user.Id), Is.EqualTo(user));
        Assert.That(await repo.GetByUsernameAsync("marko"), Is.EqualTo(user));
    }

    [Test]
    public void Constructor_RejectsDuplicateUsernamesInSeed()
    {
        var seed = new[] { NewUser("marko"), NewUser("MARKO") };

        Assert.Throws<InvalidOperationException>(() => new InMemoryUserRepository(seed));
    }
}

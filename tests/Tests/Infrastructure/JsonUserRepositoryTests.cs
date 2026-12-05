using Domain.Users;
using Infrastructure.Users;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// Testovi skladišta korisnika (ST-002, ADR-0007). "Restart" je nova instanca nad istim fajlom.
/// </summary>
[TestFixture]
public sealed class JsonUserRepositoryTests
{
    private static readonly Guid AnaId = Guid.NewGuid();
    private static readonly Guid NewId = Guid.NewGuid();
    private string _file = null!;

    [SetUp]
    public void SetUp()
    {
        _file = Path.Combine(Path.GetTempPath(), "studium-tests", Guid.NewGuid().ToString("N"), "korisnici.json");
    }

    [TearDown]
    public void TearDown()
    {
        string folder = Path.GetDirectoryName(_file)!;
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private JsonUserRepository Start() => new(_file, () => new[]
    {
        new User(AnaId, "Ana.Petrovic", UserRole.Student, "stari-hes", isActive: true),
        new User(NewId, "novi", UserRole.Assistant, passwordHash: null, isActive: true)
    });

    [Test]
    public async Task FindByUsername_IgnoresCase()
    {
        var user = await Start().FindByUsernameAsync("ana.petrovic");

        Assert.That(user!.Id, Is.EqualTo(AnaId));
    }

    [Test]
    public void Add_RejectsUsernameThatDiffersOnlyInCase()
    {
        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await Start().AddAsync(new User(Guid.NewGuid(), "ANA.petrovic", UserRole.Student, "h", true)));
    }

    [Test]
    public async Task ChangedPassword_IsKept_AfterRestart()
    {
        await Start().UpdatePasswordHashAsync(AnaId, "novi-hes");

        var user = await Start().FindByUsernameAsync("ana.petrovic");

        Assert.That(user!.PasswordHash, Is.EqualTo("novi-hes"));
    }

    [Test]
    public async Task GetAccount_ReturnsNull_WhenActivationNotCompleted()
    {
        Assert.That(await Start().GetAccountAsync(NewId), Is.Null);
    }

    [Test]
    public async Task AccountReader_ReadsTheSameUsers()
    {
        var account = await Start().FindByIdAsync(AnaId);

        Assert.Multiple(() =>
        {
            Assert.That(account!.Role, Is.EqualTo(UserRole.Student));
            Assert.That(account.IsActive, Is.True);
            Assert.That(account.IsActivated, Is.True);
        });
    }

    [Test]
    public void CorruptFile_IsReported_AndNotOverwritten()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        File.WriteAllText(_file, "{ pokvaren");

        Assert.ThrowsAsync<InvalidDataException>(async () => await Start().FindByUsernameAsync("ana.petrovic"));
        Assert.That(File.ReadAllText(_file), Is.EqualTo("{ pokvaren"));
    }
}

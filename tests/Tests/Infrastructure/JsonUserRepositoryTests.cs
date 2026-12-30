using Domain.Users;
using Infrastructure.Users;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// ST-002: trajno skladište korisnika (ADR-0009). "Restart" je ponovno otvaranje istog fajla.
/// </summary>
[TestFixture]
public sealed class JsonUserRepositoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);

    private string _folder = string.Empty;
    private string _file = string.Empty;
    private User _admin = NewUser("admin", UserRole.Administrator);
    private User _ana = NewUser("Ana.Petrovic");

    [SetUp]
    public void SetUp()
    {
        _folder = Path.Combine(Path.GetTempPath(), "studium-korisnici-" + Guid.NewGuid().ToString("N"));
        _file = Path.Combine(_folder, "korisnici.json");
        _admin = NewUser("admin", UserRole.Administrator);
        _ana = NewUser("Ana.Petrovic");
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static User NewUser(string username, UserRole role = UserRole.Student) =>
        User.Create(Guid.NewGuid(), "Ime", "Prezime", username, role).Value!;

    private JsonUserRepository Start() => JsonUserRepository.Open(_file, new[] { _admin, _ana }).Value!;

    [Test]
    public async Task AllData_IsKept_AfterRestart()
    {
        var marko = User.Create(Guid.NewGuid(), "Marko", "Marković", "marko", UserRole.Asistent,
            "marko@example.com").Value!;
        marko.ConfirmEmail();
        marko.Activate(Now);
        marko.SetPasswordHash("heš");
        await Start().AddAsync(marko);

        var user = await Start().GetByIdAsync(marko.Id);

        Assert.Multiple(() =>
        {
            Assert.That(user!.FirstName, Is.EqualTo("Marko"));
            Assert.That(user.LastName, Is.EqualTo("Marković"));
            Assert.That(user.Username, Is.EqualTo("marko"));
            Assert.That(user.Role, Is.EqualTo(UserRole.Asistent));
            Assert.That(user.Email, Is.EqualTo("marko@example.com"));
            Assert.That(user.IsEmailConfirmed, Is.True);
            Assert.That(user.IsActivated, Is.True);
            Assert.That(user.ActivatedAtUtc, Is.EqualTo(Now));
            Assert.That(user.IsActive, Is.True);
            Assert.That(user.PasswordHash, Is.EqualTo("heš"));
        });
    }

    [Test]
    public async Task ChangedPassword_IsKept_AfterRestart()
    {
        var repository = Start();
        var ana = await repository.GetByUsernameAsync("ANA.petrovic");
        ana!.SetPasswordHash("novi-heš");

        var saved = await repository.UpdateAsync(ana);

        Assert.That(saved.IsSuccess, Is.True);
        Assert.That((await Start().GetByIdAsync(_ana.Id))!.PasswordHash, Is.EqualTo("novi-heš"));
    }

    [Test]
    public async Task Deactivation_IsKept_AfterRestart()
    {
        var result = await Start().TryDeactivateAsync(_admin.Id, _ana.Id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That((await Start().GetByIdAsync(_ana.Id))!.IsActive, Is.False);
    }

    [Test]
    public async Task Deactivation_OfLastAdministrator_IsRejected()
    {
        var result = await Start().TryDeactivateAsync(_admin.Id, _admin.Id);

        Assert.That(result.Error, Is.EqualTo(UserErrors.LastActiveAdministrator));
        Assert.That((await Start().GetByIdAsync(_admin.Id))!.IsActive, Is.True);
    }

    [Test]
    public async Task Add_RejectsUsernameThatDiffersOnlyInCase_AlsoAfterRestart()
    {
        Start();

        var result = await Start().AddAsync(NewUser("ANA.petrovic"));

        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.UsernameTaken));
    }

    [Test]
    public async Task Add_InParallel_SavesSameUsernameOnlyOnce()
    {
        var repository = Start();

        var results = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(_ => Task.Run(() => repository.AddAsync(NewUser("isto.ime")))));

        Assert.That(results.Count(r => r.IsSuccess), Is.EqualTo(1));
        Assert.That(await Start().GetByUsernameAsync("isto.ime"), Is.Not.Null);
    }

    [Test]
    public async Task Update_RejectsUnknownUser()
    {
        var result = await Start().UpdateAsync(NewUser("nepoznat"));

        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.UserNotFound));
    }

    [Test]
    public async Task InitialUsers_DoNotOverwriteExistingFile()
    {
        await Start().AddAsync(NewUser("marko"));

        var reopened = JsonUserRepository.Open(_file, new[] { NewUser("drugi") }).Value!;

        Assert.That(await reopened.GetByUsernameAsync("marko"), Is.Not.Null);
        Assert.That(await reopened.GetByUsernameAsync("drugi"), Is.Null);
    }

    [TestCase("{ pokvaren")]
    [TestCase("[null]")]
    [TestCase("""[{"id":"11111111-1111-1111-1111-111111111111","firstName":"A","lastName":"B","username":"a","status":"Active"}]""")]
    [TestCase("""[{"id":"11111111-1111-1111-1111-111111111111","firstName":"A","lastName":"B","username":"a","role":"Student"}]""")]
    [TestCase("""[{"id":"11111111-1111-1111-1111-111111111111","firstName":"A","lastName":"B","username":"a","role":"Student","status":"Active"},{"id":"22222222-2222-2222-2222-222222222222","firstName":"A","lastName":"B","username":"A","role":"Student","status":"Active"}]""")]
    public void InvalidFile_IsReported_AndNotOverwritten(string content)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(_file, content);

        var opened = JsonUserRepository.Open(_file, new[] { _admin });

        Assert.That(opened.Error, Is.EqualTo(JsonUserRepository.StorageInvalid));
        Assert.That(File.ReadAllText(_file), Is.EqualTo(content));
    }

    [Test]
    public async Task FailedWrite_IsReported_AndChangeIsNotVisible()
    {
        var repository = Start();
        // Na mestu fajla je folder, pa upis ne uspeva ni na Windows-u ni na Linuxu.
        File.Delete(_file);
        Directory.CreateDirectory(_file);

        var added = await repository.AddAsync(NewUser("marko"));
        var deactivated = await repository.TryDeactivateAsync(_admin.Id, _ana.Id);

        Assert.That(added.Error, Is.EqualTo(JsonUserRepository.StorageUnavailable));
        Assert.That(await repository.GetByUsernameAsync("marko"), Is.Null);
        Assert.That(deactivated.Error, Is.EqualTo(JsonUserRepository.StorageUnavailable));
        Assert.That((await repository.GetByIdAsync(_ana.Id))!.IsActive, Is.True);
    }
}

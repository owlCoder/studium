using Application.Staff;
using Infrastructure.Demo;
using Infrastructure.Staff;
using Infrastructure.Users;
using NUnit.Framework;
using AccessRole = Application.Access.UserRole;
using AccountRole = Domain.Users.UserRole;
using UserAccount = Domain.Users.User;

namespace Tests.Persistence;

/// <summary>
/// ST-004 i ST-005 (tim 5): Petar, Ana i Marko iz početnih podataka postaju stvarni nalozi,
/// pa ih imenik osoblja (UserAccountDirectory) u Api-ju prepoznaje.
/// </summary>
[TestFixture]
public sealed class InitialAccountsTests
{
    // ---------- pozitivni ----------

    [Test]
    public async Task AddAccounts_EmptyRepository_AddsActiveStaffAccounts()
    {
        var accounts = new InMemoryUserRepository();

        var result = await InitialAcademicData.AddAccountsAsync(accounts);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(await RoleOf(accounts, InitialAcademicData.PetarId), Is.EqualTo(new[] { AccountRole.Nastavnik }));
        Assert.That(await RoleOf(accounts, InitialAcademicData.AnaId), Is.EqualTo(new[] { AccountRole.Asistent }));
        Assert.That(await RoleOf(accounts, InitialAcademicData.MarkoId), Is.EqualTo(new[] { AccountRole.Nastavnik }));
    }

    [Test]
    public async Task AddAccounts_CalledAgain_DoesNotDuplicateOrFail()
    {
        var accounts = new InMemoryUserRepository();
        await InitialAcademicData.AddAccountsAsync(accounts);

        var second = await InitialAcademicData.AddAccountsAsync(accounts);

        Assert.That(second.IsSuccess, Is.True, second.Error);
        Assert.That(await accounts.GetByUsernameAsync("petar") is UserAccount petar
            && petar.Id == InitialAcademicData.PetarId, Is.True);
    }

    [Test]
    public async Task AddAccounts_AccountAlreadyExists_IsNotChanged()
    {
        var existing = UserAccount.Create(
            InitialAcademicData.PetarId, "Petar", "Postojeći", "petar.postojeci", AccountRole.Nastavnik);
        var accounts = new InMemoryUserRepository(
            existing.Value is UserAccount account ? new[] { account } : Array.Empty<UserAccount>());

        var result = await InitialAcademicData.AddAccountsAsync(accounts);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(await accounts.GetByIdAsync(InitialAcademicData.PetarId) is UserAccount petar
            && petar.LastName == "Postojeći", Is.True);
    }

    [Test]
    public async Task AddAccounts_ThenUserAccountDirectory_SeesPetarAsActiveTeacher()
    {
        var accounts = new InMemoryUserRepository();
        await InitialAcademicData.AddAccountsAsync(accounts);
        IUserDirectory directory = new UserAccountDirectory(accounts);

        var found = await directory.ListByIdAsync(InitialAcademicData.PetarId);

        Assert.That(found.Select(u => (u.FirstName, u.LastName, u.Role, u.IsActive)),
            Is.EqualTo(new[] { ("Petar", "Petrović", AccessRole.Teacher, true) }));
    }

    // ---------- negativni ----------

    [Test]
    public async Task AddAccounts_UsernameTakenByOtherAccount_ReturnsFailure()
    {
        var other = UserAccount.Create(Guid.NewGuid(), "Drugi", "Petar", "petar", AccountRole.Student);
        var accounts = new InMemoryUserRepository(
            other.Value is UserAccount account ? new[] { account } : Array.Empty<UserAccount>());

        var result = await InitialAcademicData.AddAccountsAsync(accounts);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Empty);
        Assert.That(await RoleOf(accounts, InitialAcademicData.PetarId), Is.Empty);
    }

    // Uloga naloga kao lista: prazna ako nalog ne postoji.
    private static async Task<AccountRole[]> RoleOf(InMemoryUserRepository accounts, Guid id) =>
        await accounts.GetByIdAsync(id) is UserAccount account
            ? new[] { account.Role }
            : Array.Empty<AccountRole>();
}

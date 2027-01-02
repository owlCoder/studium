using Application.Staff;
using Application.Users;
using Domain.Users;
using AccessRole = Application.Access.UserRole;
using AccountRole = Domain.Users.UserRole;

namespace Infrastructure.Staff;

/// <summary>
/// ST-005: imenik osoblja nad stvarnim korisničkim nalozima (ST-001, <see cref="IUserRepository"/>).
/// Nalog prevodi u <see cref="UserInfo"/>: ime, ulogu i da li je aktivan.
/// Nepostojeći nalog daje praznu listu, bez null vrednosti i bez izuzetaka.
/// </summary>
public sealed class UserAccountDirectory : IUserDirectory
{
    private readonly IUserRepository _accounts;

    public UserAccountDirectory(IUserRepository accounts)
    {
        _accounts = accounts;
    }

    public async Task<IReadOnlyList<UserInfo>> ListByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var found = new List<UserInfo>();

        // Repozitorijum naloga pripada drugom timu i vraća User?; ovde se prevodi u listu.
        if (await _accounts.GetByIdAsync(userId, cancellationToken) is User account)
        {
            found.Add(ToUserInfo(account));
        }

        return found;
    }

    // Stara metoda interfejsa; naši handleri koriste ListByIdAsync.
    public async Task<UserInfo?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var found = await ListByIdAsync(userId, cancellationToken);
        return found.Count > 0 ? found[0] : default;
    }

    private static UserInfo ToUserInfo(User account) => new(
        account.Id,
        account.Username,
        account.FirstName,
        account.LastName,
        ToAccessRole(account.Role),
        account.IsActive);

    // Nalozi (ST-001) i pristup (ST-002) imaju dva različita enuma za ulogu, pa se prevode jedan na jedan.
    private static AccessRole ToAccessRole(AccountRole role) => role switch
    {
        AccountRole.Administrator => AccessRole.Administrator,
        AccountRole.Nastavnik => AccessRole.Teacher,
        AccountRole.Asistent => AccessRole.Assistant,
        _ => AccessRole.Student
    };
}

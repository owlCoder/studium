using Application.Staff;

namespace Infrastructure.Staff;

// privremeni imenik naloga u memoriji, dok se ne poveže pravi sistem naloga
public sealed class InMemoryUserDirectory : IUserDirectory
{
    // ključ je id naloga, vrednost su podaci o nalogu
    private readonly Dictionary<Guid, UserInfo> _users = new();

    // dodaje nalog u imenik
    public void Add(UserInfo user) => _users[user.Id] = user;

    // traži nalog po id-u (stara metoda, koriste je tuđi handleri)
    public Task<UserInfo?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (_users.TryGetValue(userId, out var user))
        {
            return Task.FromResult<UserInfo?>(user);
        }

        // nije nađen, vraćam podrazumevanu (praznu) vrednost
        return Task.FromResult(default(UserInfo));
    }

    // traži nalog po id-u i vraća listu: jedan nalog ako postoji, a prazna lista ako ne postoji
    public Task<IReadOnlyList<UserInfo>> ListByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var found = new List<UserInfo>();

        if (_users.TryGetValue(userId, out var user))
        {
            found.Add(user);
        }

        return Task.FromResult<IReadOnlyList<UserInfo>>(found);
    }
}

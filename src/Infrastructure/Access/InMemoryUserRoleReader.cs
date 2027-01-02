using Application.Access;

namespace Infrastructure.Access;

/// <summary>
/// Memorijske uloge korisnika (ST-018, KT2 US-16) dok se ne integriše evidencija naloga (ST-001/ST-002).
/// Ko nije na listi, smatra se studentom. Ne baca izuzetke.
/// </summary>
public sealed class InMemoryUserRoleReader : IUserRoleReader
{
    private readonly IReadOnlyDictionary<Guid, UserRole> _roles;

    public InMemoryUserRoleReader(IEnumerable<(Guid UserId, UserRole Role)>? roles)
    {
        var map = new Dictionary<Guid, UserRole>();
        foreach (var (userId, role) in roles ?? Array.Empty<(Guid, UserRole)>())
        {
            if (userId != Guid.Empty && Enum.IsDefined(role))
                map[userId] = role;
        }

        _roles = map;
    }

    public Task<UserRole> GetRoleAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var role = _roles.TryGetValue(userId, out var known) ? known : UserRole.Student;
        return Task.FromResult(role);
    }
}

using Domain.Users;

namespace Application.Auth;

/// <summary>
/// Port: čitanje i snimanje naloga pri aktivaciji (ST-002).
/// </summary>
public interface IAccountActivationRepository
{
    /// <param name="normalizedUsername">Ime već normalizovano preko <see cref="User.NormalizeUsername"/>.</param>
    Task<User?> FindByUsernameAsync(string normalizedUsername,
        CancellationToken cancellationToken = default);

    /// <summary>Snima izmenjen nalog (postavljena lozinka, poništen token).</summary>
    Task SaveAsync(User user, CancellationToken cancellationToken = default);
}
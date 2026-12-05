using System.Security.Cryptography;
using System.Text;

namespace Domain.Users;

public sealed class User
{
    public Guid Id { get; }
    public string Username { get; }
    public UserRole Role { get; }

    public string? PasswordHash { get; private set; }
    public bool IsActive { get; private set; }

    // ST-002: jednokratni aktivacioni token. Čuva se samo HEŠ tokena, nikad sam token.
    public string? ActivationTokenHash { get; private set; }
    public DateTimeOffset? ActivationTokenExpiresAt { get; private set; }

    /// <summary>Nalog je aktiviran kada ima postavljenu lozinku.</summary>
    public bool IsActivated => PasswordHash is not null;

    public User(
        Guid id,
        string username,
        UserRole role,
        string? passwordHash,
        bool isActive,
        string? activationTokenHash = null,
        DateTimeOffset? activationTokenExpiresAt = null)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Identifikator mora biti zadat.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ArgumentException("Korisničko ime je obavezno.", nameof(username));
        }

        Id = id;
        Username = username.Trim();
        Role = role;
        PasswordHash = passwordHash;
        IsActive = isActive;
        ActivationTokenHash = activationTokenHash;
        ActivationTokenExpiresAt = activationTokenExpiresAt;
    }

    public static string NormalizeUsername(string username)
    {
        return username.Trim().ToLowerInvariant();
    }

    public bool CanUseProtectedFunctions()
    {
        return IsActivated && IsActive;
    }

    /// <summary>
    /// Dodeljuje nalogu novi aktivacioni token (čuva se samo heš) sa rokom važenja.
    /// Novi token zamenjuje prethodni, pa stari prestaje da važi.
    /// </summary>
    public void IssueActivationToken(string tokenHash, DateTimeOffset expiresAt, DateTimeOffset now)
    {
        if (IsActivated)
        {
            throw new InvalidOperationException("Nalog je već aktiviran.");
        }

        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            throw new ArgumentException("Heš tokena je obavezan.", nameof(tokenHash));
        }

        if (expiresAt <= now)
        {
            throw new ArgumentException("Rok važenja mora biti u budućnosti.", nameof(expiresAt));
        }

        ActivationTokenHash = tokenHash;
        ActivationTokenExpiresAt = expiresAt;
    }

    /// <summary>
    /// Da li zadati heš odgovara važećem tokenu ovog naloga u trenutku <paramref name="now"/>.
    /// Token ne važi ako je nalog već aktiviran, ako tokena nema ili ako je istekao.
    /// </summary>
    public bool HasValidActivationToken(string tokenHash, DateTimeOffset now)
    {
        if (IsActivated || ActivationTokenHash is null || ActivationTokenExpiresAt is null)
        {
            return false;
        }

        // U trenutku isteka token više ne važi (isto pravilo kao kod sesije).
        if (now >= ActivationTokenExpiresAt.Value)
        {
            return false;
        }

        // Poređenje u konstantnom vremenu, da se po brzini odgovora ne može pogađati token.
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(ActivationTokenHash),
            Encoding.UTF8.GetBytes(tokenHash));
    }

    /// <summary>
    /// Postavlja prvu lozinku i poništava aktivacioni token (jednokratnost).
    /// Ne menja IsActive: deaktiviran nalog ostaje deaktiviran.
    /// </summary>
    public void CompleteActivation(string passwordHash)
    {
        if (IsActivated)
        {
            throw new InvalidOperationException("Nalog je već aktiviran.");
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("Heš lozinke je obavezan.", nameof(passwordHash));
        }

        PasswordHash = passwordHash;
        ActivationTokenHash = null;
        ActivationTokenExpiresAt = null;
    }
}
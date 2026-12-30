using Domain.Common;

namespace Application.Users;

/// <summary>
/// ST-002: port za heširanje lozinki. Aktivacija, prijava i promena lozinke koriste samo ovaj interfejs.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>
    /// Vraća heš sa ugrađenom solju i parametrima; isti ulaz svaki put daje drugačiji rezultat.
    /// Prazna lozinka daje neuspeh sa šifrom iz PasswordErrorCodes.
    /// </summary>
    Result<string> Hash(string password);

    /// <summary>Vraća false za pogrešnu lozinku i za neispravan ili prazan heš.</summary>
    bool Verify(string password, string storedHash);
}

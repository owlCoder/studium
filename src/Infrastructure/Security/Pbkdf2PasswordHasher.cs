using System.Security.Cryptography;
using Application.Users;
using Domain.Common;
using Domain.Users;

namespace Infrastructure.Security;

/// <summary>
/// Heširanje lozinki algoritmom PBKDF2-HMAC-SHA256 sa nasumičnom solju po lozinci.
/// Format zapisa: PBKDF2-SHA256$iteracije$so(base64)$heš(base64).
/// Broj iteracija je upisan u sam heš, pa se kasnije može povećati bez prekida starih naloga.
/// </summary>
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    public const int DefaultIterations = 600000;

    private const string Prefix = "PBKDF2-SHA256";
    private const int SaltSize = 16;
    private const int HashSize = 32;

    private readonly int _iterations;

    public Pbkdf2PasswordHasher()
        : this(DefaultIterations)
    {
    }

    /// <summary>Broj iteracija se zadaje samo u testovima; nedozvoljena vrednost se zamenjuje podrazumevanom.</summary>
    public Pbkdf2PasswordHasher(int iterations)
    {
        _iterations = iterations > 0 ? iterations : DefaultIterations;
    }

    public Result<string> Hash(string password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return Result<string>.Failure(PasswordErrorCodes.PasswordRequired);
        }

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, _iterations, HashAlgorithmName.SHA256, HashSize);

        return Result<string>.Success(
            $"{Prefix}${_iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}");
    }

    public bool Verify(string password, string storedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash))
        {
            return false;
        }

        string[] parts = storedHash.Split('$');
        if (parts.Length != 4 || parts[0] != Prefix ||
            !int.TryParse(parts[1], out int iterations) || iterations < 1)
        {
            return false;
        }

        byte[] salt = Decode(parts[2]);
        byte[] expected = Decode(parts[3]);
        if (salt.Length == 0 || expected.Length == 0)
        {
            return false;
        }

        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);

        // Poređenje u konstantnom vremenu, da se po brzini odgovora ne može pogađati heš.
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    // Neispravan zapis daje prazan niz.
    private static byte[] Decode(string base64)
    {
        var buffer = new byte[base64.Length];
        return Convert.TryFromBase64String(base64, buffer, out int written) ? buffer[..written] : [];
    }
}

using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Application.Identity;
using Domain.Common;

namespace Infrastructure.Identity;

/// <summary>
/// US-7.5: PRIVREMENI memorijski adapter za sesije, dok se ne integriše ST-002.
/// Čuva samo SHA-256 heš tokena, nikad sam token.
/// Kad ST-002 uđe u main, u Program.cs se ISessionReader poveže na njihovu evidenciju sesija.
/// </summary>
public sealed class InMemorySessionReader : ISessionReader
{
    private readonly ConcurrentDictionary<string, Guid> _userByTokenHash = new(StringComparer.Ordinal);

    public Result Register(string sessionToken, Guid userId)
    {
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            return Result.Failure(SessionErrorCodes.TokenRequired);
        }

        if (userId == Guid.Empty)
        {
            return Result.Failure(SessionErrorCodes.UserRequired);
        }

        _userByTokenHash[Hash(sessionToken)] = userId;
        return Result.Success();
    }

    public bool Revoke(string sessionToken)
    {
        return !string.IsNullOrWhiteSpace(sessionToken)
            && _userByTokenHash.TryRemove(Hash(sessionToken), out _);
    }

    public Task<Result<Guid>> FindUserIdAsync(
        string sessionToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionToken)
            || !_userByTokenHash.TryGetValue(Hash(sessionToken), out var userId))
        {
            return Task.FromResult(Result<Guid>.Failure(SessionErrorCodes.SessionNotFound, Guid.Empty));
        }

        return Task.FromResult(Result<Guid>.Success(userId));
    }

    private static string Hash(string sessionToken)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sessionToken)));
    }
}

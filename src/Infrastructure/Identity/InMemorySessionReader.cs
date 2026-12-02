using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Application.Identity;
using Domain.Common;

namespace Infrastructure.Identity;


public sealed class InMemorySessionReader : ISessionReader
{
    private readonly ConcurrentDictionary<string, Guid> _userByTokenHash = new(StringComparer.Ordinal);

        public Result Register(string sessionToken, Guid userId)
    {
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            return Result.Fail(SessionErrorCodes.TokenRequired);
        }

        if (userId == Guid.Empty)
        {
            return Result.Fail(SessionErrorCodes.UserRequired);
        }

        _userByTokenHash[Hash(sessionToken)] = userId;
        return Result.Ok();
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
            return Task.FromResult(Result<Guid>.Fail(SessionErrorCodes.SessionNotFound, Guid.Empty));
        }

        return Task.FromResult(Result<Guid>.Ok(userId));
    }

    private static string Hash(string sessionToken)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sessionToken)));
    }
}

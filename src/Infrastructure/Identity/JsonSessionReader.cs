using System.Security.Cryptography;
using System.Text;
using Application.Identity;
using Domain.Common;

namespace Infrastructure.Identity;

public sealed class JsonSessionReader : ISessionReader
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(8);

    private readonly string _path;
    private readonly TimeProvider _time;

    public JsonSessionReader(string path, TimeProvider time)
    {
        _path = path;
        _time = time;
    }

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

        var tokenHash = Hash(sessionToken);
        var now = _time.GetUtcNow();
        var saved = IdentityJsonFile.Change(_path, content =>
        {
            content.Sessions.RemoveAll(row => row.TokenHash == tokenHash || row.ExpiresAt <= now);
            content.Sessions.Add(new IdentityJsonFile.SessionRow { TokenHash = tokenHash, UserId = userId, ExpiresAt = now + Lifetime });
        });
        return saved ? Result.Success() : Result.Failure(SessionErrorCodes.StorageUnavailable);
    }

    public bool Revoke(string sessionToken)
    {
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            return false;
        }

        var tokenHash = Hash(sessionToken);
        var removed = 0;
        var saved = IdentityJsonFile.Change(_path, content => removed = content.Sessions.RemoveAll(row => row.TokenHash == tokenHash));
        return saved && removed > 0;
    }

    public Task<Result<Guid>> FindUserIdAsync(
        string sessionToken,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(sessionToken))
        {
            var tokenHash = Hash(sessionToken);
            foreach (var row in IdentityJsonFile.Read(_path).Sessions)
            {
                if (row.TokenHash == tokenHash && row.UserId != Guid.Empty && row.ExpiresAt > _time.GetUtcNow())
                {
                    return Task.FromResult(Result<Guid>.Success(row.UserId));
                }
            }
        }

        return Task.FromResult(Result<Guid>.Failure(SessionErrorCodes.SessionNotFound, Guid.Empty));
    }

    private static string Hash(string sessionToken)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sessionToken)));
    }
}


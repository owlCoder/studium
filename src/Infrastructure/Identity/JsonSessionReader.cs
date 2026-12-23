using System.Security.Cryptography;
using System.Text;
using Application.Identity;
using Domain.Common;

namespace Infrastructure.Identity;

public sealed class JsonSessionReader : ISessionReader
{
    private readonly string _path;

    public JsonSessionReader(string path)
    {
        _path = path;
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
        IdentityJsonFile.Change(_path, content =>
        {
            content.Sessions.RemoveAll(row => row.TokenHash == tokenHash);
            content.Sessions.Add(new IdentityJsonFile.SessionRow { TokenHash = tokenHash, UserId = userId });
        });
        return Result.Success();
    }

    public bool Revoke(string sessionToken)
    {
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            return false;
        }

        var tokenHash = Hash(sessionToken);
        var removed = 0;
        IdentityJsonFile.Change(_path, content => removed = content.Sessions.RemoveAll(row => row.TokenHash == tokenHash));
        return removed > 0;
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
                if (row.TokenHash == tokenHash && row.UserId != Guid.Empty)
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


using System.Security.Cryptography;
using Domain.Results;

namespace Domain.Users;

public sealed class ActivationCode
{
    private readonly object _gate = new();

    public Guid UserId { get; }
    public string Code { get; }
    public DateTimeOffset ExpiresAtUtc { get; }
    public DateTimeOffset? UsedAtUtc { get; private set; }

    private ActivationCode(Guid userId, string code, DateTimeOffset expiresAtUtc)
    {
        UserId = userId;
        Code = code;
        ExpiresAtUtc = expiresAtUtc;
    }

    public static ActivationCode Issue(Guid userId, DateTimeOffset nowUtc, TimeSpan lifetime)
    { 
        var bytes = RandomNumberGenerator.GetBytes(32);
        var code = Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        return new ActivationCode(userId, code, nowUtc.Add(lifetime));
    }

    public Result Use(DateTimeOffset nowUtc)
    {
        lock (_gate)
        {
            if (UsedAtUtc.HasValue)
            {
                return Result.Failure(new Error(ActivationErrorCodes.CodeAlreadyUsed, "Kod je već iskorišćen."));
            }
            if (nowUtc >= ExpiresAtUtc)
            {
                return Result.Failure(new Error(ActivationErrorCodes.CodeExpired, "Kod je istekao."));
            }
            UsedAtUtc = nowUtc;
            return Result.Success();
        }
    }
}

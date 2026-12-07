using System.Security.Cryptography;

namespace Domain.Users;

public sealed class ActivationCode
{
    private readonly object _gate = new();

    public Guid UserId { get; }
    public string Code { get; }
    public DateTimeOffset ExpiresAtUtc { get; }
    public DateTimeOffset? UsedAtUtc { get; private set; }

    public ActivationCode(Guid userId, string code, DateTimeOffset expiresAtUtc)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("ID korisnika ne smije biti prazan.", nameof(userId));
        }
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Kod je obavezan.", nameof(code));
        }
        UserId = userId;
        Code = code;
        ExpiresAtUtc = expiresAtUtc;
    }

    public static ActivationCode Issue(Guid userId, DateTimeOffset nowUtc, TimeSpan lifetime)
    {
        // 32 nasumična bajta (base64url): kod je jedinstven i ne može da se pogodi.
        var bytes = RandomNumberGenerator.GetBytes(32);
        var code = Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        return new ActivationCode(userId, code, nowUtc.Add(lifetime));
    }

    public void MarkUsed(DateTimeOffset nowUtc)
    {
        lock (_gate)
        {
            if (UsedAtUtc.HasValue)
            {
                throw new InvalidOperationException("Kod je već iskorišćen.");
            }
            if (nowUtc >= ExpiresAtUtc)
            {
                throw new InvalidOperationException("Kod je istekao.");
            }
            UsedAtUtc = nowUtc;
        }
    }
}

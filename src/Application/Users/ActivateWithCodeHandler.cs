using Domain.Users;

namespace Application.Users;

public sealed class ActivateWithCodeHandler
{
    private readonly IUserRepository _users;
    private readonly IActivationCodeRepository _codes;
    private readonly TimeProvider _time;

    public ActivateWithCodeHandler(
        IUserRepository users, IActivationCodeRepository codes, TimeProvider? time = null)
    {
        _users = users;
        _codes = codes;
        _time = time ?? TimeProvider.System;
    }

    public async Task<User> HandleAsync(string code, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Kod je obavezan.", nameof(code));
        }
        var activation = await _codes.GetByCodeAsync(code.Trim(), cancellationToken)
            ?? throw new KeyNotFoundException("Kod nije pronađen.");

        var user = await _users.GetByIdAsync(activation.UserId, cancellationToken)
            ?? throw new KeyNotFoundException("Korisnik ne postoji.");

        if (user.IsActivated)
        {
            throw new InvalidOperationException("Nalog je već aktiviran.");
        }
        var now = _time.GetUtcNow();
        activation.MarkUsed(now);   // istekao ili iskorišćen kod ovde baca izuzetak
        user.Activate(now);

        await _users.UpdateAsync(user, cancellationToken);
        return user;
    }
}

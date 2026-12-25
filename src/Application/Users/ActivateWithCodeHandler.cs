using Domain.Results;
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

    public async Task<Result<User>> HandleAsync(string? code, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Result<User>.Failure(new Error(ActivationErrorCodes.CodeRequired, "Kod je obavezan."));
        }
        var activation = await _codes.GetByCodeAsync(code.Trim(), cancellationToken);
        if (activation is null)
        {
            return Result<User>.Failure(new Error(ActivationErrorCodes.CodeNotFound, "Kod nije pronađen."));
        }
        var user = await _users.GetByIdAsync(activation.UserId, cancellationToken);
        if (user is null)
        {
            return Result<User>.Failure(new Error(ActivationErrorCodes.UserNotFound, "Korisnik ne postoji."));
        }
        if (user.IsActivated)
        {
            return Result<User>.Failure(new Error(ActivationErrorCodes.AlreadyActivated, "Nalog je već aktiviran."));
        }
        var now = _time.GetUtcNow();

        var used = activation.Use(now);
        if (!used.IsSuccess)
        {
            return Result<User>.Failure(used.Error);
        }
        var activated = user.Activate(now);
        if (!activated.IsSuccess)
        {
            return Result<User>.Failure(activated.Error);
        }
        var saved = await _users.UpdateAsync(user, cancellationToken);
        if (!saved.IsSuccess)
        {
            return Result<User>.Failure(new Error(ActivationErrorCodes.UserNotFound, "Korisnik ne postoji."));
        }
        return Result<User>.Success(user);
    }
}

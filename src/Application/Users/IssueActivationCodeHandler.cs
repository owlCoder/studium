using Domain.Results;
using Domain.Users;

namespace Application.Users;

public sealed class IssueActivationCodeHandler
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    private readonly AdministratorGuard _guard;
    private readonly IUserRepository _users;
    private readonly IActivationCodeRepository _codes;
    private readonly TimeProvider _time;

    public IssueActivationCodeHandler(
        AdministratorGuard guard,
        IUserRepository users,
        IActivationCodeRepository codes,
        TimeProvider? time = null)
    {
        _guard = guard;
        _users = users;
        _codes = codes;
        _time = time ?? TimeProvider.System;
    }

    public async Task<Result<ActivationCode>> HandleAsync(
        Guid actorId, Guid targetUserId, CancellationToken cancellationToken = default)
    {
        var check = await _guard.CheckAdministratorAsync(actorId, cancellationToken);
        if (!check.IsSuccess)
        {
            return Result<ActivationCode>.Failure(check.Error);
        }
        var user = await _users.GetByIdAsync(targetUserId, cancellationToken);
        if (user is null)
        {
            return Result<ActivationCode>.Failure(
                new Error(ActivationErrorCodes.UserNotFound, "Korisnik ne postoji."));
        }
        if (user.IsActivated)
        {
            return Result<ActivationCode>.Failure(
                new Error(ActivationErrorCodes.AlreadyActivated, "Nalog je već aktiviran."));
        }
        var code = ActivationCode.Issue(user.Id, _time.GetUtcNow(), Lifetime);
        await _codes.SaveAsync(code, cancellationToken);
        return Result<ActivationCode>.Success(code);
    }
}

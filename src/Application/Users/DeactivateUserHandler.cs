using System;
using System.Threading;
using System.Threading.Tasks;
using Domain.Common;
using Domain.Users;

namespace Application.Users;

public sealed class DeactivateUserHandler
{
    private readonly IUserRepository _userRepository;
    private readonly AdministratorGuard _administratorGuard;

    public DeactivateUserHandler(
        IUserRepository userRepository,
        AdministratorGuard administratorGuard)
    {
        _userRepository = userRepository;
        _administratorGuard = administratorGuard;
    }

    public async Task<Result> HandleAsync(
        Guid actorId,
        Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Result.Failure(UserErrors.RequestCancelled);
        }

        var authorization = await _administratorGuard.AuthorizeAdministratorAsync(
            actorId,
            cancellationToken);

        if (authorization.IsFailure)
        {
            return authorization;
        }

        return await _userRepository.TryDeactivateAsync(
            actorId,
            targetUserId,
            cancellationToken);
    }
}

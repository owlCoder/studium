using System;
using System.Threading;
using System.Threading.Tasks;
using Domain.Common;

namespace Application.Users;

public sealed class DeactivateUserHandler
{
    private readonly IUserRepository _userRepository;
    private readonly AdministratorGuard _administratorGuard;

    public DeactivateUserHandler(
        IUserRepository userRepository,
        AdministratorGuard administratorGuard)
    {
        _userRepository = userRepository
            ?? throw new ArgumentNullException(nameof(userRepository));

        _administratorGuard = administratorGuard
            ?? throw new ArgumentNullException(nameof(administratorGuard));
    }

    public async Task<Result> HandleAsync(
        Guid actorId,
        Guid targetUserId,
        CancellationToken cancellationToken = default)
    {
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
using Domain.Results;
using Domain.Users;

namespace Application.Users;

public sealed class AdministratorGuard
{
    private readonly IUserRepository _users;

    public AdministratorGuard(IUserRepository users)
    {
        _users = users;
    }

    public async Task<Result> CheckAdministratorAsync(Guid actorId, CancellationToken cancellationToken = default)
    {
        var actor = await _users.GetByIdAsync(actorId, cancellationToken);
        if (actor is null)
        {
            return Result.Failure(new Error(ActivationErrorCodes.NotAuthenticated, "Akter nije identifikovan."));
        }
        if (actor.Role != UserRole.Administrator || !actor.IsActive)
        {
            return Result.Failure(new Error(ActivationErrorCodes.NotAuthorized, "Samo administrator može da izvrši ovu radnju."));
        }
        return Result.Success();
    }
}

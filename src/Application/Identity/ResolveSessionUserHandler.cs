using Domain.Common;

namespace Application.Identity;

/// <summary>
/// US-7.5: ID korisnika iz tokena sesije, samo ako sesija postoji i nalog je aktivan.
/// </summary>
public sealed class ResolveSessionUserHandler
{
    private readonly ISessionReader _sessions;
    private readonly IAccountStatusReader _accounts;

    public ResolveSessionUserHandler(ISessionReader sessions, IAccountStatusReader accounts)
    {
        _sessions = sessions;
        _accounts = accounts;
    }

    public async Task<Result<Guid>> HandleAsync(
        string sessionToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            return Result<Guid>.Failure(SessionErrorCodes.TokenRequired, Guid.Empty);
        }

        var session = await _sessions.FindUserIdAsync(sessionToken, cancellationToken);
        if (!session.IsSuccess)
        {
            return session;
        }
        if (session.Value == Guid.Empty)
        {
            return Result<Guid>.Failure(SessionErrorCodes.SessionNotFound, Guid.Empty);
        }

        var isActive = await _accounts.IsActiveAsync(session.Value, cancellationToken);
        return isActive
            ? session
            : Result<Guid>.Failure(SessionErrorCodes.AccountInactive, Guid.Empty);
    }
}

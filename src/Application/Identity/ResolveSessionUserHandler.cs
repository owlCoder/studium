using Domain.Common;
namespace Application.Identity;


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
            return Result<Guid>.Fail(SessionErrorCodes.TokenRequired, Guid.Empty);
        }

                var session = await _sessions.FindUserIdAsync(sessionToken, cancellationToken);
        if (!session.Success)
        {
            return session;
        }

        var isActive = await _accounts.IsActiveAsync(session.Value, cancellationToken);
        return isActive
            ? session
            : Result<Guid>.Fail(SessionErrorCodes.AccountInactive, Guid.Empty);
    }
    }

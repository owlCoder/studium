using Application.Sessions;

namespace Api.Access;

public sealed class SessionRequestIdentityResolver : IRequestIdentityResolver
{
    private readonly ResolveSessionHandler _sessions;

    public SessionRequestIdentityResolver(ResolveSessionHandler sessions)
    {
        _sessions = sessions;
    }

    public Task<Guid?> ResolveUserIdAsync(
        HttpContext httpContext,
        CancellationToken cancellationToken = default)
    {
        string? token = BearerToken.Read(httpContext.Request);
        return _sessions.HandleAsync(token, cancellationToken);
    }
}

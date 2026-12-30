using Api.Identity;

namespace Api.Courses.Access;

/// <summary>
/// ST-003: identitet uzima isključivo iz prijavljene sesije (ST-002),
/// nikad iz rute, query-ja ili tela zahteva.
/// </summary>
public sealed class SessionRequestIdentityResolver : IRequestIdentityResolver
{
    public Task<Guid?> ResolveUserIdAsync(
        HttpContext httpContext,
        CancellationToken cancellationToken = default)
    {
        Guid? userId = httpContext.User.TryGetSessionUserId(out var sessionUserId)
            ? sessionUserId
            : null;

        return Task.FromResult(userId);
    }
}

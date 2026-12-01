namespace Api.Access;

public interface IRequestIdentityResolver
{
    Task<Guid?> ResolveUserIdAsync(
        HttpContext httpContext,
        CancellationToken cancellationToken = default);
}

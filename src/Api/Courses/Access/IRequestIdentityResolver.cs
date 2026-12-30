namespace Api.Courses.Access;

public interface IRequestIdentityResolver
{
    Task<Guid?> ResolveUserIdAsync(
        HttpContext httpContext,
        CancellationToken cancellationToken = default);
}

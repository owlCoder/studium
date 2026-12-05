using Application.Access;
using Domain.Users;

namespace Api.Access;

public sealed class RequireAccessEndpointFilter : IEndpointFilter
{
    public const string AuthenticatedUserIdItemKey = "AuthenticatedUserId";

    private readonly IReadOnlyCollection<UserRole> _allowedRoles;

    public RequireAccessEndpointFilter(IReadOnlyCollection<UserRole> allowedRoles)
    {
        _allowedRoles = allowedRoles;
    }

    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var identityResolver = httpContext.RequestServices
            .GetRequiredService<IRequestIdentityResolver>();
        var authorization = httpContext.RequestServices
            .GetRequiredService<AuthorizeRequestHandler>();

        Guid? userId = await identityResolver.ResolveUserIdAsync(
            httpContext, httpContext.RequestAborted);

        var decision = await authorization.HandleAsync(
            userId, _allowedRoles, httpContext.RequestAborted);

        if (decision == AccessDecision.Unauthenticated)
        {
            return Results.Json(
                new { error = "Niste prijavljeni." },
                statusCode: StatusCodes.Status401Unauthorized);
        }

        if (decision == AccessDecision.Forbidden)
        {
            return Results.Json(
                new { error = "Nemate pravo da izvršite ovu radnju." },
                statusCode: StatusCodes.Status403Forbidden);
        }

        httpContext.Items[AuthenticatedUserIdItemKey] = userId!.Value;
        return await next(context);
    }
}

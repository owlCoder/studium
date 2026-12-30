using Domain.Users;

namespace Api.Courses.Access;

public sealed class RequireAccessEndpointFilter : IEndpointFilter
{
    private readonly IReadOnlyCollection<UserRole> _allowedRoles;

    public RequireAccessEndpointFilter(IReadOnlyCollection<UserRole> allowedRoles)
    {
        _allowedRoles = allowedRoles;
    }

    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var denied = await EndpointAccess.DenyUnlessAsync(context.HttpContext, _allowedRoles);

        return denied is null ? await next(context) : denied;
    }
}

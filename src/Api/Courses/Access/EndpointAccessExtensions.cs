using Domain.Users;

namespace Api.Courses.Access;

public static class EndpointAccessExtensions
{
    public static TBuilder RequireRoles<TBuilder>(
        this TBuilder builder,
        params UserRole[] allowedRoles)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.AddEndpointFilter(new RequireAccessEndpointFilter(allowedRoles));
    }
}

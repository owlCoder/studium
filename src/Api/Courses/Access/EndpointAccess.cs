using Application.Courses.Access;
using Domain.Users;

namespace Api.Courses.Access;

/// <summary>
/// ST-003: jedino mesto gde se odluka o pristupu prevodi u HTTP odgovor (401 ili 403).
/// </summary>
public static class EndpointAccess
{
    /// <summary>Vraća null ako je pristup dozvoljen, inače odgovor kojim se zahtev odbija.</summary>
    public static async Task<IResult?> DenyUnlessAsync(
        HttpContext httpContext,
        IReadOnlyCollection<UserRole> allowedRoles)
    {
        var identityResolver = httpContext.RequestServices
            .GetRequiredService<IRequestIdentityResolver>();
        var authorization = httpContext.RequestServices
            .GetRequiredService<AuthorizeRequestHandler>();

        Guid? userId = await identityResolver.ResolveUserIdAsync(
            httpContext, httpContext.RequestAborted);

        var decision = await authorization.HandleAsync(
            userId, allowedRoles, httpContext.RequestAborted);

        return decision switch
        {
            AccessDecision.Allowed => null,
            AccessDecision.Forbidden => Results.Json(
                new { error = "Nemate pravo da izvršite ovu radnju." },
                statusCode: StatusCodes.Status403Forbidden),
            _ => Results.Json(
                new { error = "Niste prijavljeni." },
                statusCode: StatusCodes.Status401Unauthorized)
        };
    }
}

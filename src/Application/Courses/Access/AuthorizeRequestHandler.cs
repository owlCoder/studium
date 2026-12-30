using Domain.Users;

namespace Application.Courses.Access;

public sealed class AuthorizeRequestHandler
{
    private readonly IAccountReader _accounts;

    public AuthorizeRequestHandler(IAccountReader accounts)
    {
        _accounts = accounts;
    }

    public async Task<AccessDecision> HandleAsync(
        Guid? userId,
        IReadOnlyCollection<UserRole> allowedRoles,
        CancellationToken cancellationToken = default)
    {
        if (userId is null || userId == Guid.Empty)
            return AccessDecision.Unauthenticated;

        // citanje iz baze podataka svaki put
        var found = await _accounts.FindByIdAsync(userId.Value, cancellationToken);

        if (found.Value is not AccountInfo account || !account.IsActive || !account.IsActivated)
            return AccessDecision.Unauthenticated;

        return allowedRoles.Contains(account.Role)
            ? AccessDecision.Allowed
            : AccessDecision.Forbidden;
    }
}

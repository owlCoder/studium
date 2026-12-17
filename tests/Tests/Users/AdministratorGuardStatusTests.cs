using Application.Users;
using Domain.Users;
using Infrastructure.Users;
using NUnit.Framework;

namespace Tests.Users;

public class AdministratorGuardStatusTests
{
    [Test]
    public void DeactivatedAdministrator_IsRejected()
    {
        var admin = new User(Guid.NewGuid(), "Stari", "Admin", "stari.admin", UserRole.Administrator);
        admin.Deactivate();
        var guard = new AdministratorGuard(new InMemoryUserRepository(new[] { admin }));

        Assert.ThrowsAsync<ActorNotAuthorizedException>(() => guard.EnsureAdministratorAsync(admin.Id));
    }
} 
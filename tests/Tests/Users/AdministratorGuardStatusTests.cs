using Application.Users;
using Domain.Users;
using Infrastructure.Users;
using NUnit.Framework;

namespace Tests.Users;

public class AdministratorGuardStatusTests
{
    [Test]
    public async Task DeactivatedAdministrator_IsRejected()
    {
        var admin = new User(Guid.NewGuid(), "Stari", "Admin", "stari.admin", UserRole.Administrator);
        admin.Deactivate();
        var guard = new AdministratorGuard(new InMemoryUserRepository(new[] { admin }));

        var result = await guard.CheckAdministratorAsync(admin.Id);

        Assert.That(result.Error!.Code, Is.EqualTo(ActivationErrorCodes.NotAuthorized));
    }
}

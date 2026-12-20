using Application.Users;
using Domain.Users;
using Infrastructure.Users;
using NUnit.Framework;

namespace Tests.Application;

public class AdministratorGuardTests
{
    private static (AdministratorGuard Guard, InMemoryUserRepository Repo) Create()
    {
        var repo = new InMemoryUserRepository(DemoUsers.Seed());
        return (new AdministratorGuard(repo), repo);
    }

    [Test]
    public async Task Administrator_IsAllowed()
    {
        var (guard, _) = Create();

        var result = await guard.CheckAdministratorAsync(DemoUsers.AdminId);

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public async Task Student_IsRejected()
    {
        var (guard, _) = Create();

        var result = await guard.CheckAdministratorAsync(DemoUsers.StudentId);

        Assert.That(result.Error!.Code, Is.EqualTo(ActivationErrorCodes.NotAuthorized));
    }

    [Test]
    public async Task Teacher_IsRejected()
    {
        var (guard, repo) = Create();
        var teacher = new User(Guid.NewGuid(), "Nina", "Nastavnik", "nina", UserRole.Nastavnik);
        await repo.AddAsync(teacher);

        var result = await guard.CheckAdministratorAsync(teacher.Id);

        Assert.That(result.Error!.Code, Is.EqualTo(ActivationErrorCodes.NotAuthorized));
    }

    [Test]
    public async Task UnknownActor_IsNotAuthenticated()
    {
        var (guard, _) = Create();

        var result = await guard.CheckAdministratorAsync(Guid.NewGuid());

        Assert.That(result.Error!.Code, Is.EqualTo(ActivationErrorCodes.NotAuthenticated));
    }
}

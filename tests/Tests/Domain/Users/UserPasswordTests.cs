using Domain.Users;
using NUnit.Framework;

namespace Tests.Domain.Users;

[TestFixture]
public sealed class UserPasswordTests
{
    private static User NewUser() =>
        User.Create(Guid.NewGuid(), "Ana", "Petrović", "ana", UserRole.Student).Value!;

    [Test]
    public void NewUser_HasNoPassword()
    {
        Assert.That(NewUser().PasswordHash, Is.Null);
    }

    [Test]
    public void SetPasswordHash_StoresHash()
    {
        var user = NewUser();

        Assert.That(user.SetPasswordHash("heš").IsSuccess, Is.True);
        Assert.That(user.PasswordHash, Is.EqualTo("heš"));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void SetPasswordHash_RejectsBlankHash_AndKeepsOldOne(string blank)
    {
        var user = NewUser();
        user.SetPasswordHash("heš");

        var result = user.SetPasswordHash(blank);

        Assert.That(result.Error, Is.EqualTo(PasswordErrorCodes.PasswordHashRequired));
        Assert.That(user.PasswordHash, Is.EqualTo("heš"));
    }
}

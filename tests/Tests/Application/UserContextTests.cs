using Application.Access;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// Korisnik bez id-a ili sa nepoznatom ulogom nije ispravan, ali ništa ne pada.
/// </summary>
[TestFixture]
public sealed class UserContextTests
{
    [Test]
    public void UserWithIdAndRole_IsValid()
    {
        var user = new UserContext(Guid.NewGuid(), UserRole.Student);

        Assert.That(user.IsValid, Is.True);
    }

    [Test]
    public void EmptyUser_IsNotValid()
    {
        var user = new UserContext(Guid.Empty, UserRole.Student);

        Assert.That(user.IsValid, Is.False);
    }

    [Test]
    public void UnknownRole_IsNotValid()
    {
        var user = new UserContext(Guid.NewGuid(), (UserRole)99);

        Assert.That(user.IsValid, Is.False);
    }
}

using Domain.Users;
using NUnit.Framework;

namespace Tests.Domain;

public class UserTests
{
    [Test]
    public void Constructor_NormalizesUsername_AndTrimsNames()
    {
        var user = new User(Guid.NewGuid(), "  Ana ", " Anić  ", "  ANA.Anic ", UserRole.Student);

        Assert.That(user.FirstName, Is.EqualTo("Ana"));
        Assert.That(user.LastName, Is.EqualTo("Anić"));
        Assert.That(user.Username, Is.EqualTo("ana.anic"));
        Assert.That(user.Role, Is.EqualTo(UserRole.Student));
    }

    [Test]
    public void Constructor_RejectsEmptyId()
    {
        Assert.Throws<ArgumentException>(
            () => new User(Guid.Empty, "Ana", "Anić", "ana", UserRole.Student));
    }

    [TestCase("", "Anić", "ana")]
    [TestCase("  ", "Anić", "ana")]
    [TestCase("Ana", "", "ana")]
    [TestCase("Ana", "   ", "ana")]
    [TestCase("Ana", "Anić", "")]
    [TestCase("Ana", "Anić", "   ")]
    public void Constructor_RejectsBlankFields(string firstName, string lastName, string username)
    {
        Assert.Throws<ArgumentException>(
            () => new User(Guid.NewGuid(), firstName, lastName, username, UserRole.Student));
    }

    [Test]
    public void Email_IsNullByDefault()
    {
        var user = new User(Guid.NewGuid(), "Ana", "Anić", "ana", UserRole.Student);

        Assert.That(user.Email, Is.Null);
    }
}

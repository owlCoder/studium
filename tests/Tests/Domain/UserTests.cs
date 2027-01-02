using Domain.Users;
using NUnit.Framework;

namespace Tests.Domain;

public class UserTests
{
    [Test]
    public void Create_NormalizesUsername_AndTrimsNames()
    {
        var result = User.Create(Guid.NewGuid(), "  Ana ", " Anić  ", "  ANA.Anic ", UserRole.Student);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value!.FirstName, Is.EqualTo("Ana"));
        Assert.That(result.Value.LastName, Is.EqualTo("Anić"));
        Assert.That(result.Value.Username, Is.EqualTo("ana.anic"));
        Assert.That(result.Value.Role, Is.EqualTo(UserRole.Student));
    }

    [Test]
    public void Create_RejectsEmptyId()
    {
        var result = User.Create(Guid.Empty, "Ana", "Anić", "ana", UserRole.Student);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.UserIdRequired));
    }

    [TestCase("", "Anić", "ana", UserErrorCodes.FirstNameRequired)]
    [TestCase("  ", "Anić", "ana", UserErrorCodes.FirstNameRequired)]
    [TestCase("Ana", "", "ana", UserErrorCodes.LastNameRequired)]
    [TestCase("Ana", "   ", "ana", UserErrorCodes.LastNameRequired)]
    [TestCase("Ana", "Anić", "", UserErrorCodes.UsernameRequired)]
    [TestCase("Ana", "Anić", "   ", UserErrorCodes.UsernameRequired)]
    public void Create_RejectsBlankFields(string firstName, string lastName, string username, string expectedCode)
    {
        var result = User.Create(Guid.NewGuid(), firstName, lastName, username, UserRole.Student);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(expectedCode));
    }

    [Test]
    public void Create_RejectsUndefinedRole()
    {
        var result = User.Create(Guid.NewGuid(), "Ana", "Anić", "ana", (UserRole)99);

        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.RoleInvalid));
    }

    [TestCase("nije-email")]
    [TestCase("@primer.com")]
    [TestCase("ana@")]
    [TestCase("a@@b.com")]
    public void Create_RejectsInvalidEmail(string email)
    {
        var result = User.Create(Guid.NewGuid(), "Ana", "Anić", "ana", UserRole.Student, email);

        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.EmailInvalid));
    }

    [Test]
    public void Create_NormalizesEmail()
    {
        var result = User.Create(Guid.NewGuid(), "Ana", "Anić", "ana", UserRole.Student, "  Ana@Primer.com ");

        Assert.That(result.Value!.Email, Is.EqualTo("ana@primer.com"));
    }

    [Test]
    public void Email_IsNullByDefault()
    {
        var result = User.Create(Guid.NewGuid(), "Ana", "Anić", "ana", UserRole.Student);

        Assert.That(result.Value!.Email, Is.Null);
    }
}

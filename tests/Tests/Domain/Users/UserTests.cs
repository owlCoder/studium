using System;
using Domain.Users;
using NUnit.Framework;

namespace Tests.Domain.Users;

[TestFixture]
public sealed class UserTests
{
    [Test]
    public void Create_SetsPropertiesAndNormalizesValues()
    {
        var id = Guid.NewGuid();

        var result = User.Create(id, "  Petar ", " Petrović  ", " PETAR ", UserRole.Student);

        Assert.That(result.IsSuccess, Is.True);
        var user = result.Value!;

        Assert.Multiple(() =>
        {
            Assert.That(user.Id, Is.EqualTo(id));
            Assert.That(user.FirstName, Is.EqualTo("Petar"));
            Assert.That(user.LastName, Is.EqualTo("Petrović"));
            Assert.That(user.Username, Is.EqualTo("petar"));
            Assert.That(user.Role, Is.EqualTo(UserRole.Student));
        });
    }

    [Test]
    public void Create_RejectsEmptyId()
    {
        var result = User.Create(Guid.Empty, "Petar", "Petrović", "petar", UserRole.Student);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.UserIdRequired));
    }

    [TestCase("")]
    [TestCase(" ")]
    public void Create_RejectsBlankFirstName(string firstName)
    {
        var result = User.Create(Guid.NewGuid(), firstName, "Petrović", "petar", UserRole.Student);

        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.FirstNameRequired));
    }

    [TestCase("")]
    [TestCase(" ")]
    public void Create_RejectsBlankLastName(string lastName)
    {
        var result = User.Create(Guid.NewGuid(), "Petar", lastName, "petar", UserRole.Student);

        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.LastNameRequired));
    }

    [TestCase("")]
    [TestCase(" ")]
    public void Create_RejectsBlankUsername(string username)
    {
        var result = User.Create(Guid.NewGuid(), "Petar", "Petrović", username, UserRole.Student);

        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.UsernameRequired));
    }

    [Test]
    public void Create_RejectsUndefinedRole()
    {
        var result = User.Create(Guid.NewGuid(), "Petar", "Petrović", "petar", (UserRole)999);

        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.RoleInvalid));
    }
}

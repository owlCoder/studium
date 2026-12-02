
using System;
using Domain.Users;
using NUnit.Framework;

namespace Tests.Domain.Users;

[TestFixture]
public sealed class UserTests
{
    [Test]
    public void Constructor_SetsPropertiesAndNormalizesValues()
    {
        var id = Guid.NewGuid();

        var user = new User(
            id,
            "  Petar ",
            " Petrović  ",
            " PETAR ",
            UserRole.Student);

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
    public void Constructor_RejectsEmptyId()
    {
        Assert.That(
            () => new User(Guid.Empty, "Petar", "Petrović", "petar", UserRole.Student),
            Throws.TypeOf<ArgumentException>());
    }

    [TestCase("")]
    [TestCase(" ")]
    public void Constructor_RejectsBlankFirstName(string firstName)
    {
        Assert.That(
            () => new User(Guid.NewGuid(), firstName, "Petrović", "petar", UserRole.Student),
            Throws.TypeOf<ArgumentException>());
    }

    [TestCase("")]
    [TestCase(" ")]
    public void Constructor_RejectsBlankLastName(string lastName)
    {
        Assert.That(
            () => new User(Guid.NewGuid(), "Petar", lastName, "petar", UserRole.Student),
            Throws.TypeOf<ArgumentException>());
    }

    [TestCase("")]
    [TestCase(" ")]
    public void Constructor_RejectsBlankUsername(string username)
    {
        Assert.That(
            () => new User(Guid.NewGuid(), "Petar", "Petrović", username, UserRole.Student),
            Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void Constructor_RejectsUndefinedRole()
    {
        Assert.That(
            () => new User(
                Guid.NewGuid(),
                "Petar",
                "Petrović",
                "petar",
                (UserRole)999),
            Throws.TypeOf<ArgumentOutOfRangeException>());
    }
}

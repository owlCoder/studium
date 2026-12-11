using System;
using Domain.Users;
using NUnit.Framework;

namespace Tests.Domain.Users;

[TestFixture]
public sealed class UserStatusTests
{
    [Test]
    public void NewUser_StartsAsActive()
    {
        var user = new User(
            Guid.NewGuid(),
            "Stefan",
            "Despotovski",
            "stefan",
            UserRole.Student);

        Assert.Multiple(() =>
        {
            Assert.That(user.Status, Is.EqualTo(UserStatus.Active));
            Assert.That(user.IsActive, Is.True);
        });
    }

    [Test]
    public void TryDeactivate_WhenActive_ChangesStatusToInactive()
    {
        var user = new User(
            Guid.NewGuid(),
            "Pera",
            "Peric",
            "pera",
            UserRole.Student);

        var result = user.TryDeactivate();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(user.Status, Is.EqualTo(UserStatus.Inactive));
            Assert.That(user.IsActive, Is.False);
        });
    }

    [Test]
    public void TryDeactivate_WhenAlreadyInactive_ReturnsFailure()
    {
        var user = new User(
            Guid.NewGuid(),
            "Pera",
            "Peric",
            "pera",
            UserRole.Student);

        user.TryDeactivate();

        var result = user.TryDeactivate();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(
                result.Error,
                Is.EqualTo(UserErrors.UserAlreadyInactive));

            Assert.That(user.Status, Is.EqualTo(UserStatus.Inactive));
        });
    }
}

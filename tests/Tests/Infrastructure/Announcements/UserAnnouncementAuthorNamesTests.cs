using Application.Announcements;
using Application.Users;
using Domain.Users;
using Infrastructure.Announcements;
using Moq;
using NUnit.Framework;

namespace Tests.Infrastructure.Announcements;

// US-8.9: ime autora iz korisničkih naloga.
[TestFixture]
public sealed class UserAnnouncementAuthorNamesTests
{
    [Test]
    public async Task NameOfAsync_WhenUserExists_ReturnsFirstAndLastName()
    {
        // Arrange
        var id = Guid.NewGuid();
        var created = User.Create(id, "Ana", "Anić", "ana.anic", UserRole.Nastavnik);
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(created.Value);

        // Act
        var name = await new UserAnnouncementAuthorNames(users.Object).NameOfAsync(id);

        // Assert
        Assert.That(name, Is.EqualTo("Ana Anić"));
    }

    [Test] // Nalog nije nađen (repozitorijum nije podešen za taj Id) → opšti naziv, ne prazno
    public async Task NameOfAsync_WhenUserDoesNotExist_ReturnsUnknownAuthor()
    {
        // Arrange
        var users = new Mock<IUserRepository>();

        // Act
        var name = await new UserAnnouncementAuthorNames(users.Object).NameOfAsync(Guid.NewGuid());

        // Assert
        Assert.That(name, Is.EqualTo(AnnouncementAuthor.Unknown));
    }
}

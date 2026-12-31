using Application.Announcements;
using Application.Enrollments;
using Domain.Announcements;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Announcements;

// US-8.9: student uz obaveštenje dobija ime autora.
[TestFixture]
public sealed class StudentAnnouncementAuthorTests
{
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private readonly Guid _student = Guid.NewGuid();
    private readonly Guid _offering = Guid.NewGuid();
    private readonly Guid _author = Guid.NewGuid();

    private Mock<IStudentOfferingsReader> Offerings()
    {
        var offerings = new Mock<IStudentOfferingsReader>();
        offerings.Setup(r => r.ListActiveForStudentAsync(_student, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new EnrolledOfferingDto(_offering, "ERS", "2026/27") });
        return offerings;
    }

    private Mock<IAnnouncementRepository> OnePublished()
    {
        var published = Announcement.Restore(Guid.NewGuid(), _offering, _author, "Kolokvijum", "Sala 3", AnnouncementState.Published, Day, Day, Day);
        var announcements = new Mock<IAnnouncementRepository>();
        announcements.Setup(r => r.ListByOfferingAsync(_offering, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { published });
        return announcements;
    }

    [Test]
    public async Task HandleAsync_WhenAuthorIsKnown_ReturnsAuthorName()
    {
        // Arrange
        var authors = new Mock<IAnnouncementAuthorNames>();
        authors.Setup(a => a.NameOfAsync(_author, It.IsAny<CancellationToken>())).ReturnsAsync("Ana Anić");
        var handler = new ListStudentAnnouncementsHandler(Offerings().Object, OnePublished().Object, authors.Object);

        // Act
        var result = await handler.HandleAsync(_student);

        // Assert
        Assert.That(result.Single().AuthorName, Is.EqualTo("Ana Anić"));
    }

    [Test]
    public async Task HandleAsync_WithoutAuthorSource_ReturnsUnknownAuthor()
    {
        // Arrange
        var handler = new ListStudentAnnouncementsHandler(Offerings().Object, OnePublished().Object);

        // Act
        var result = await handler.HandleAsync(_student);

        // Assert
        Assert.That(result.Single().AuthorName, Is.EqualTo(AnnouncementAuthor.Unknown));
    }
}

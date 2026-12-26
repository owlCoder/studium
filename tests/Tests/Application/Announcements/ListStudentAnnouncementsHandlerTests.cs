using Application.Announcements;
using Application.Enrollments;
using Domain.Announcements;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Announcements;

[TestFixture]
public sealed class ListStudentAnnouncementsHandlerTests
{
    [Test] // Test iz zadatka US-8.6
    public async Task HandleAsync_StudentDobijaDvaObjavljena_ANeDobijaNacrt()
    {
        // Arrange
        var student = Guid.NewGuid();
        var offering = Guid.NewGuid();
        var author = Guid.NewGuid();
        var day = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        var older = Announcement.Restore(Guid.NewGuid(), offering, author, "Starije", "Tekst", AnnouncementState.Published, day, day, day);
        var newer = Announcement.Restore(Guid.NewGuid(), offering, author, "Novije", "Tekst", AnnouncementState.Published, day, day.AddDays(1), day.AddDays(1));
        var draft = Announcement.CreateDraft(Guid.NewGuid(), offering, author, "Nacrt", "Tekst", day.AddDays(2));

        var offerings = new Mock<IStudentOfferingsReader>();
        offerings.Setup(r => r.ListActiveForStudentAsync(student, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new EnrolledOfferingDto(offering, "ERS", "2026/27") });
        var announcements = new Mock<IAnnouncementRepository>();
        announcements.Setup(r => r.ListByOfferingAsync(offering, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { older, draft, newer });

        // Act
        var result = await new ListStudentAnnouncementsHandler(offerings.Object, announcements.Object).HandleAsync(student);

        // Assert
        Assert.That(result.Select(a => a.Title), Is.EqualTo(new[] { "Novije", "Starije" }));
    }
}

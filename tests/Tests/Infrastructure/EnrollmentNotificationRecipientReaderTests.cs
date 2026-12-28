using Application.DTOs;
using Application.Interfaces;
using Infrastructure.Notifications;
using Moq;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// ST-017: primaoci obaveštenja čitaju se iz upisa, bez pucanja kada upisa nema.
/// </summary>
[TestFixture]
public sealed class EnrollmentNotificationRecipientReaderTests
{
    private static readonly Guid Offering = Guid.NewGuid();

    [Test]
    public async Task ListActiveStudentsAsync_RepositoryReturnsNull_ReturnsEmptyList()
    {
        // Arrange
        var enrollments = new Mock<IEnrollmentRepository>();
        enrollments
            .Setup(r => r.GetEnrollmentsByOfferingAsync(Offering))
            .ReturnsAsync((List<StudentEnrollmentDto>)null!);
        var reader = new EnrollmentNotificationRecipientReader(enrollments.Object);

        // Act
        var recipients = await reader.ListActiveStudentsAsync(Offering);

        // Assert
        Assert.That(recipients, Is.Empty);
    }

    [Test]
    public async Task ListActiveStudentsAsync_ReturnsOnlyActiveStudents()
    {
        // Arrange
        var active = Guid.NewGuid();
        var inactive = Guid.NewGuid();
        var enrollments = new Mock<IEnrollmentRepository>();
        enrollments
            .Setup(r => r.GetEnrollmentsByOfferingAsync(Offering))
            .ReturnsAsync(new List<StudentEnrollmentDto>
            {
                new(Guid.NewGuid(), active, true),
                new(Guid.NewGuid(), inactive, false)
            });
        var reader = new EnrollmentNotificationRecipientReader(enrollments.Object);

        // Act
        var recipients = await reader.ListActiveStudentsAsync(Offering);

        // Assert
        Assert.That(recipients, Is.EqualTo(new[] { active }));
    }
}

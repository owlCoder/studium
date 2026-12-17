using Moq;
using NUnit.Framework;
using Application.Attendance;
using Domain.Attendance;
using Domain.TeachingSessions;
using Infrastructure.Attendance;

namespace Tests.Application.Attendance;

/// <summary>
/// Kvar skladišta pri unosu prisustva (ST-032). Ako upis ne uspe, nastavnik
/// ne sme da dobije utisak da je prisustvo sačuvano: greška mora da stigne
/// do pozivaoca. Memorijsko skladište nikad ne puca, pa kvar glumi Moq.
/// </summary>
[TestFixture]
public sealed class RecordAttendanceStorageFailureTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid GroupId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Test]
    public void Handle_WhenSaveFails_ThrowsInsteadOfReportingSuccess()
    {
        // Arrange
        var session = new TeachingSession(
            Guid.NewGuid(), "Vežbe", OfferingId, GroupId,
            new DateTime(2026, 11, 7, 10, 0, 0),
            new DateTime(2026, 11, 7, 11, 30, 0),
            "Učionica 101");
        session.MarkHeld();

        var eligibility = new InMemoryEligibilityProvider()
            .Add(OfferingId, GroupId, StudentId);

        var attendance = new Mock<IAttendanceRepository>();
        attendance
            .Setup(r => r.GetOrCreateAsync(session.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SessionAttendance(session.Id));
        attendance
            .Setup(r => r.SaveAsync(It.IsAny<SessionAttendance>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Disk je pun."));

        var handler = new RecordAttendanceHandler(eligibility, attendance.Object);

        // Act
        var error = Assert.ThrowsAsync<IOException>(
            async () => await handler.HandleAsync(
                session, StudentId, AttendanceState.Prisutan, ActorId));

        // Assert
        Assert.That(error!.Message, Is.EqualTo("Disk je pun."));
        attendance.Verify(
            r => r.SaveAsync(It.IsAny<SessionAttendance>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }
}

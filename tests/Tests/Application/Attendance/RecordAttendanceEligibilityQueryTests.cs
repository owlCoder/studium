using Moq;
using NUnit.Framework;
using Application.Attendance;
using Domain.Attendance;
using Domain.TeachingSessions;
using Infrastructure.Attendance;

namespace Tests.Application.Attendance;

/// <summary>
/// Podobnost dolazi iz modula drugog tima (ST-006) kroz port
/// <see cref="IEligibilityProvider"/>. Pravilo (ADR-0005): podobnost se računa za
/// izvođenje i grupu termina, u trenutku početka termina, a ne u trenutku unosa.
/// Moq proverava da handler postavlja baš to pitanje.
/// </summary>
[TestFixture]
public sealed class RecordAttendanceEligibilityQueryTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid GroupId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly DateTime StartsAt = new(2026, 11, 7, 10, 0, 0);

    [Test]
    public async Task Handle_AsksEligibilityForSessionGroupAtSessionStart()
    {
        // Arrange
        var session = new TeachingSession(
            Guid.NewGuid(), "Vežbe", OfferingId, GroupId,
            StartsAt, StartsAt.AddMinutes(90), "Učionica 101");
        session.MarkHeld();

        var eligibility = new Mock<IEligibilityProvider>();
        eligibility
            .Setup(e => e.ListEligibleStudentIdsAsync(
                It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { StudentId });

        var attendance = new InMemoryAttendanceRepository();
        var handler = new RecordAttendanceHandler(eligibility.Object, attendance);

        // Act
        await handler.HandleAsync(session, StudentId, AttendanceState.Prisutan, ActorId);

        // Assert
        eligibility.Verify(
            e => e.ListEligibleStudentIdsAsync(
                OfferingId, GroupId, StartsAt, It.IsAny<CancellationToken>()),
            Times.Once);

        var stored = await attendance.GetAsync(session.Id);
        Assert.That(stored!.StateOf(StudentId), Is.EqualTo(AttendanceState.Prisutan));
    }
}

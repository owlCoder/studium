using Domain.Attendance;
using NUnit.Framework;

namespace Tests.Application.Attendance;

/// <summary>
/// Evidencija vraćena iz skladišta zadržava iste zapise (ST-032).
/// </summary>
[TestFixture]
public sealed class SessionAttendanceRestoreTests
{
    private static readonly Guid Session = Guid.NewGuid();
    private static readonly Guid Teacher = Guid.NewGuid();

    [Test]
    public void Restore_KeepsRecordsWithSameIds()
    {
        var ana = new AttendanceRecord(Guid.NewGuid(), Session, Guid.NewGuid(), AttendanceState.Prisutan, Teacher, "kasnila 5 min");
        var marko = new AttendanceRecord(Guid.NewGuid(), Session, Guid.NewGuid(), AttendanceState.Odsutan, Teacher);

        var attendance = SessionAttendance.Restore(Session, new[] { ana, marko });

        Assert.Multiple(() =>
        {
            Assert.That(attendance.SessionId, Is.EqualTo(Session));
            Assert.That(attendance.Records.Select(r => r.Id), Is.EquivalentTo(new[] { ana.Id, marko.Id }));
            Assert.That(attendance.StateOf(ana.StudentId), Is.EqualTo(AttendanceState.Prisutan));
            Assert.That(attendance.StateOf(marko.StudentId), Is.EqualTo(AttendanceState.Odsutan));
        });
    }

    [Test]
    public void Restore_WithoutRecords_GivesEmptyAttendance()
    {
        var attendance = SessionAttendance.Restore(Session, Array.Empty<AttendanceRecord>());

        Assert.That(attendance.Records, Is.Empty);
    }

    [Test]
    public void RecordAfterRestore_ChangesSameRecord()
    {
        var ana = new AttendanceRecord(Guid.NewGuid(), Session, Guid.NewGuid(), AttendanceState.Odsutan, Teacher);
        var attendance = SessionAttendance.Restore(Session, new[] { ana });

        var changed = attendance.Record(ana.StudentId, AttendanceState.Prisutan, Teacher);

        Assert.Multiple(() =>
        {
            Assert.That(changed.Id, Is.EqualTo(ana.Id));
            Assert.That(attendance.Records, Has.Count.EqualTo(1));
            Assert.That(attendance.StateOf(ana.StudentId), Is.EqualTo(AttendanceState.Prisutan));
        });
    }

    [Test]
    public void Restore_RejectsRecordOfOtherSession()
    {
        var foreign = new AttendanceRecord(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), AttendanceState.Prisutan, Teacher);

        Assert.Throws<ArgumentException>(() => SessionAttendance.Restore(Session, new[] { foreign }));
    }

    [Test]
    public void Restore_RejectsTwoRecordsForSameStudent()
    {
        var student = Guid.NewGuid();
        var first = new AttendanceRecord(Guid.NewGuid(), Session, student, AttendanceState.Prisutan, Teacher);
        var second = new AttendanceRecord(Guid.NewGuid(), Session, student, AttendanceState.Odsutan, Teacher);

        Assert.Throws<ArgumentException>(() => SessionAttendance.Restore(Session, new[] { first, second }));
    }
}

using Domain.Attendance;
using Infrastructure.Attendance;
using NUnit.Framework;

namespace Tests.Infrastructure.Attendance;

/// <summary>
/// Prisustvo sačuvano u JSON fajlu ostaje i posle ponovnog pokretanja (ST-032, ADR-0006).
/// </summary>
[TestFixture]
public sealed class JsonAttendanceRepositoryTests
{
    private static readonly Guid Teacher = Guid.NewGuid();
    private string _directory = null!;
    private string _path = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(Path.GetTempPath(), "studium-tests", Guid.NewGuid().ToString("N"));
        _path = Path.Combine(_directory, "prisustvo.json");
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Test]
    public async Task SavedRecords_AreSameAfterRestart()
    {
        var session = Guid.NewGuid();
        var ana = Guid.NewGuid();
        var marko = Guid.NewGuid();
        var repository = new JsonAttendanceRepository(_path);
        var attendance = await repository.GetOrCreateAsync(session);
        var anaRecord = attendance.Record(ana, AttendanceState.Prisutan, Teacher, "kasnila 5 min");
        attendance.Record(marko, AttendanceState.Odsutan, Teacher);
        await repository.SaveAsync(attendance);

        var loaded = await new JsonAttendanceRepository(_path).GetAsync(session);

        Assert.That(loaded, Is.Not.Null);
        var anaLoaded = loaded!.Records.Single(r => r.StudentId == ana);
        Assert.Multiple(() =>
        {
            Assert.That(loaded.Records, Has.Count.EqualTo(2));
            Assert.That(anaLoaded.Id, Is.EqualTo(anaRecord.Id));
            Assert.That(anaLoaded.State, Is.EqualTo(AttendanceState.Prisutan));
            Assert.That(anaLoaded.ActorId, Is.EqualTo(Teacher));
            Assert.That(anaLoaded.Note, Is.EqualTo("kasnila 5 min"));
            Assert.That(loaded.StateOf(marko), Is.EqualTo(AttendanceState.Odsutan));
        });
    }

    [Test]
    public async Task FailedSave_DoesNotLeaveUnsavedEntryInMemory()
    {
        var session = Guid.NewGuid();
        var ana = Guid.NewGuid();
        var marko = Guid.NewGuid();
        var repository = new JsonAttendanceRepository(_path);
        var attendance = await repository.GetOrCreateAsync(session);
        attendance.Record(ana, AttendanceState.Prisutan, Teacher);
        await repository.SaveAsync(attendance);
        var saved = File.ReadAllText(_path);

        // Na mestu fajla je folder, pa upis ne uspeva ni na Windows-u ni na Linuxu.
        File.Delete(_path);
        Directory.CreateDirectory(_path);
        var current = await repository.GetOrCreateAsync(session);
        current.Record(marko, AttendanceState.Odsutan, Teacher);
        Assert.CatchAsync(() => repository.SaveAsync(current));

        // Fajl je ponovo dostupan: Ana je uneta, a Markov nesačuvan unos se ne vidi.
        Directory.Delete(_path);
        File.WriteAllText(_path, saved);
        var loaded = await repository.GetAsync(session);
        Assert.That(loaded!.StateOf(ana), Is.EqualTo(AttendanceState.Prisutan));
        Assert.That(loaded.Records.Any(r => r.StudentId == marko), Is.False);
    }

    [Test]
    public async Task RepeatedEntryAfterRestart_ChangesSameRecord()
    {
        var session = Guid.NewGuid();
        var ana = Guid.NewGuid();
        var first = new JsonAttendanceRepository(_path);
        var attendance = await first.GetOrCreateAsync(session);
        var original = attendance.Record(ana, AttendanceState.Odsutan, Teacher);
        await first.SaveAsync(attendance);

        var second = new JsonAttendanceRepository(_path);
        var reloaded = await second.GetOrCreateAsync(session);
        reloaded.Record(ana, AttendanceState.Prisutan, Teacher);
        await second.SaveAsync(reloaded);

        var final = await new JsonAttendanceRepository(_path).GetAsync(session);
        Assert.That(final!.Records, Has.Count.EqualTo(1));
        Assert.That(final.Records[0].Id, Is.EqualTo(original.Id));
        Assert.That(final.Records[0].State, Is.EqualTo(AttendanceState.Prisutan));
    }

    [Test]
    public async Task UnknownSession_HasNoAttendance()
    {
        var repository = new JsonAttendanceRepository(_path);

        Assert.That(await repository.GetAsync(Guid.NewGuid()), Is.Null);
    }

    [Test]
    public async Task ParallelEntriesForSameSession_AreAllKeptAfterRestart()
    {
        var session = Guid.NewGuid();
        var students = Enumerable.Range(0, 100).Select(_ => Guid.NewGuid()).ToArray();
        var repository = new JsonAttendanceRepository(_path);

        await Task.WhenAll(students.Select(student => Task.Run(async () =>
        {
            var attendance = await repository.GetOrCreateAsync(session);
            attendance.Record(student, AttendanceState.Prisutan, Teacher);
            await repository.SaveAsync(attendance);
        })));

        var loaded = await new JsonAttendanceRepository(_path).GetAsync(session);
        Assert.That(loaded!.Records.Select(r => r.StudentId), Is.EquivalentTo(students));
    }

    [Test]
    public void CorruptFile_IsReported_NotSilentlyEmptied()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(_path, "[ { \"sessionId\": ");
        var repository = new JsonAttendanceRepository(_path);

        // Greška stiže pri upotrebi; fajl ostaje kakav je bio.
        Assert.ThrowsAsync<InvalidDataException>(() => repository.GetAsync(Guid.NewGuid()));
        Assert.ThrowsAsync<InvalidDataException>(() => repository.GetOrCreateAsync(Guid.NewGuid()));
        Assert.That(File.ReadAllText(_path), Is.EqualTo("[ { \"sessionId\": "));
    }
}

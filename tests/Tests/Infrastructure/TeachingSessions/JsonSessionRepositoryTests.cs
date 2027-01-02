using Domain.TeachingSessions;
using Infrastructure.TeachingSessions;
using NUnit.Framework;

namespace Tests.Infrastructure.TeachingSessions;

/// <summary>
/// Termini sačuvani u JSON fajlu ostaju i posle ponovnog pokretanja (ST-031, ADR-0006).
/// "Ponovno pokretanje" je nova instanca skladišta nad istim fajlom.
/// </summary>
[TestFixture]
public sealed class JsonSessionRepositoryTests
{
    private static readonly DateTime Start = new(2026, 11, 7, 10, 0, 0);
    private string _directory = null!;
    private string _path = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(Path.GetTempPath(), "studium-tests", Guid.NewGuid().ToString("N"));
        _path = Path.Combine(_directory, "termini.json");
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private static TeachingSession NewSession(Guid offeringId, Guid? groupId = null, int minute = 0) =>
        new(Guid.NewGuid(), "Vežbe", offeringId, groupId,
            Start.AddMinutes(minute), Start.AddMinutes(minute + 90), "Učionica 101");

    [Test]
    public async Task SavedSession_IsFoundAfterRestart_WithAllData()
    {
        var offering = Guid.NewGuid();
        var v1 = Guid.NewGuid();
        var session = NewSession(offering, v1);
        await new JsonSessionRepository(_path).AddAsync(session);

        var loaded = await new JsonSessionRepository(_path).GetByIdAsync(session.Id);

        Assert.That(loaded, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(loaded!.Kind, Is.EqualTo("Vežbe"));
            Assert.That(loaded.OfferingId, Is.EqualTo(offering));
            Assert.That(loaded.GroupId, Is.EqualTo(v1));
            Assert.That(loaded.StartsAt, Is.EqualTo(session.StartsAt));
            Assert.That(loaded.EndsAt, Is.EqualTo(session.EndsAt));
            Assert.That(loaded.Location, Is.EqualTo("Učionica 101"));
            Assert.That(loaded.State, Is.EqualTo(SessionState.Planiran));
        });
    }

    [Test]
    public async Task WholeOfferingSession_KeepsNoGroupAfterRestart()
    {
        var session = NewSession(Guid.NewGuid());
        await new JsonSessionRepository(_path).AddAsync(session);

        var loaded = await new JsonSessionRepository(_path).GetByIdAsync(session.Id);

        Assert.That(loaded!.TargetsWholeOffering, Is.True);
    }

    [TestCase(SessionState.Odrzan)]
    [TestCase(SessionState.Otkazan)]
    public async Task ChangedState_IsKeptAfterRestart(SessionState state)
    {
        var repository = new JsonSessionRepository(_path);
        var session = NewSession(Guid.NewGuid());
        await repository.AddAsync(session);
        if (state == SessionState.Odrzan) session.MarkHeld(); else session.Cancel();
        await repository.UpdateAsync(session);

        var loaded = await new JsonSessionRepository(_path).GetByIdAsync(session.Id);

        Assert.That(loaded!.State, Is.EqualTo(state));
    }

    [Test]
    public async Task SessionsOfDay_AreFoundAfterRestart()
    {
        var offering = Guid.NewGuid();
        var repository = new JsonSessionRepository(_path);
        var first = NewSession(offering);
        var second = NewSession(offering, minute: 120);
        await repository.AddAsync(first);
        await repository.AddAsync(second);
        await repository.AddAsync(NewSession(Guid.NewGuid()));

        var listed = await new JsonSessionRepository(_path)
            .ListByOfferingAndDateAsync(offering, DateOnly.FromDateTime(Start));

        Assert.That(listed.Select(s => s.Id), Is.EquivalentTo(new[] { first.Id, second.Id }));
    }

    [Test]
    public async Task MissingFile_GivesEmptyStorage()
    {
        var repository = new JsonSessionRepository(_path);

        Assert.That(await repository.GetByIdAsync(Guid.NewGuid()), Is.Null);
        Assert.That(File.Exists(_path), Is.False);
    }

    [Test]
    public void UpdateOfUnknownSession_Throws_AndWritesNothing()
    {
        var repository = new JsonSessionRepository(_path);

        Assert.ThrowsAsync<InvalidOperationException>(() => repository.UpdateAsync(NewSession(Guid.NewGuid())));
        Assert.That(File.Exists(_path), Is.False);
    }

    [Test]
    public void CorruptFile_IsReported_NotSilentlyEmptied()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(_path, "{ ovo nije json");
        var repository = new JsonSessionRepository(_path);

        // Greška stiže pri upotrebi, a ni pokušaj upisa ne prepisuje fajl.
        Assert.ThrowsAsync<InvalidDataException>(() => repository.GetByIdAsync(Guid.NewGuid()));
        Assert.ThrowsAsync<InvalidDataException>(() => repository.AddAsync(NewSession(Guid.NewGuid())));
        Assert.That(File.ReadAllText(_path), Is.EqualTo("{ ovo nije json"));
    }

    [Test]
    public async Task FailedWrite_DoesNotLeaveSessionInMemory()
    {
        var repository = new JsonSessionRepository(_path);
        var session = NewSession(Guid.NewGuid());
        await repository.GetByIdAsync(session.Id); // fajl (još ne postoji) je učitan

        // Na mestu fajla je folder, pa upis ne uspeva ni na Windows-u ni na Linuxu.
        Directory.CreateDirectory(_path);
        Assert.CatchAsync(() => repository.AddAsync(session));

        Assert.That(await repository.GetByIdAsync(session.Id), Is.Null);
    }

    [Test]
    public async Task FailedUpdate_DoesNotLeaveChangedStateInMemory()
    {
        var repository = new JsonSessionRepository(_path);
        var session = NewSession(Guid.NewGuid());
        await repository.AddAsync(session);
        var saved = File.ReadAllText(_path);

        // Na mestu fajla je folder, pa upis ne uspeva ni na Windows-u ni na Linuxu.
        File.Delete(_path);
        Directory.CreateDirectory(_path);
        var held = (await repository.GetByIdAsync(session.Id))!;
        held.MarkHeld();
        Assert.CatchAsync(() => repository.UpdateAsync(held));

        // Fajl je ponovo dostupan, a u njemu termin i dalje Planiran.
        Directory.Delete(_path);
        File.WriteAllText(_path, saved);
        var stored = await repository.GetByIdAsync(session.Id);
        Assert.That(stored!.State, Is.EqualTo(SessionState.Planiran));
    }

    [Test]
    public async Task CorruptFile_OnceFixed_IsReadWithoutRestart()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(_path, "{ ovo nije json");
        var repository = new JsonSessionRepository(_path);
        Assert.ThrowsAsync<InvalidDataException>(() => repository.GetByIdAsync(Guid.NewGuid()));

        File.WriteAllText(_path, "[]");
        var session = NewSession(Guid.NewGuid());
        await repository.AddAsync(session);

        Assert.That(await new JsonSessionRepository(_path).GetByIdAsync(session.Id), Is.Not.Null);
    }

    [Test]
    public async Task ParallelAdds_AreAllKeptAfterRestart()
    {
        var offering = Guid.NewGuid();
        var repository = new JsonSessionRepository(_path);
        var sessions = Enumerable.Range(0, 200).Select(i => NewSession(offering, minute: i)).ToArray();

        await Task.WhenAll(sessions.Select(s => Task.Run(() => repository.AddAsync(s))));

        var listed = await new JsonSessionRepository(_path)
            .ListByOfferingAndDateAsync(offering, DateOnly.FromDateTime(Start));
        Assert.That(listed.Select(s => s.Id), Is.EquivalentTo(sessions.Select(s => s.Id)));
        Assert.That(Directory.GetFiles(_directory, "*.tmp"), Is.Empty);
    }
}

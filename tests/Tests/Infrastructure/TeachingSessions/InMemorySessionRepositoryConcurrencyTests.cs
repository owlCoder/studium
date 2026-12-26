using Domain.TeachingSessions;
using Infrastructure.TeachingSessions;
using NUnit.Framework;

namespace Tests.Infrastructure.TeachingSessions;

/// <summary>
/// Skladište termina koriste istovremeno svi zahtevi API-ja (ST-031),
/// pa ne sme da izgubi termin niti da pukne kada se upis i čitanje preklope.
/// </summary>
[TestFixture]
public sealed class InMemorySessionRepositoryConcurrencyTests
{
    private const int Count = 2000;
    private static readonly DateOnly Day = new(2026, 11, 7);

    private static TeachingSession NewSession(Guid offeringId, int minute) =>
        new(Guid.NewGuid(), "Vezbe", offeringId, null,
            Day.ToDateTime(new TimeOnly(8, 0)).AddMinutes(minute),
            Day.ToDateTime(new TimeOnly(8, 0)).AddMinutes(minute + 90),
            "A1");

    [Test]
    public async Task ParallelAdds_KeepEverySession()
    {
        var repository = new InMemorySessionRepository();
        var offering = Guid.NewGuid();
        var sessions = Enumerable.Range(0, Count).Select(i => NewSession(offering, i % 600)).ToArray();

        await Task.WhenAll(sessions.Select(s => Task.Run(() => repository.AddAsync(s))));

        var listed = await repository.ListByOfferingAndDateAsync(offering, Day);
        Assert.That(listed.Select(s => s.Id), Is.EquivalentTo(sessions.Select(s => s.Id)));
    }

    [Test]
    public void ReadsDuringAdds_DoNotThrow()
    {
        var repository = new InMemorySessionRepository();
        var offering = Guid.NewGuid();

        var writes = Enumerable.Range(0, Count)
            .Select(i => Task.Run(() => repository.AddAsync(NewSession(offering, i % 600))));
        var reads = Enumerable.Range(0, Count)
            .Select(_ => Task.Run(() => repository.ListByOfferingAndDateAsync(offering, Day)));

        Assert.DoesNotThrowAsync(() => Task.WhenAll(writes.Concat<Task>(reads)));
    }

    [Test]
    public async Task ParallelUpdates_OfDifferentSessions_AllApply()
    {
        var repository = new InMemorySessionRepository();
        var offering = Guid.NewGuid();
        var sessions = Enumerable.Range(0, Count).Select(i => NewSession(offering, i % 600)).ToArray();
        foreach (var session in sessions)
            await repository.AddAsync(session);

        await Task.WhenAll(sessions.Select(s => Task.Run(() =>
        {
            s.MarkHeld();
            return repository.UpdateAsync(s);
        })));

        var listed = await repository.ListByOfferingAndDateAsync(offering, Day);
        Assert.That(listed, Has.Count.EqualTo(Count));
        Assert.That(listed.All(s => s.State == SessionState.Odrzan), Is.True);
    }

    [Test]
    public void UpdateOfUnknownSession_StillThrows()
    {
        var repository = new InMemorySessionRepository();

        Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.UpdateAsync(NewSession(Guid.NewGuid(), 0)));
    }
}

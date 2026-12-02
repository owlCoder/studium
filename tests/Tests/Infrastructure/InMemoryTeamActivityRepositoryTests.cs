using Application.TeamActivities;
using Domain.TeamActivities;
using Infrastructure.TeamActivities;
using NUnit.Framework;

namespace Tests.Infrastructure;

[TestFixture]
public sealed class InMemoryTeamActivityRepositoryTests
{
    private static readonly DateTime Start = new(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc);

    private static TeamActivity TeamActivityOf(string name) =>
        TeamActivity.TryCreate(Guid.NewGuid(), Guid.NewGuid(), name, "Opis", Start, Start.AddDays(7)).TeamActivity!;

    [Test]
    public async Task ListAsync_ReturnsEmptyCollectionForNewRepository()
    {
        var repository = new InMemoryTeamActivityRepository();

        var result = await repository.ListAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Activities, Is.Empty);
        });
    }

    [Test]
    public async Task AddAsync_StoresActivityForLaterListing()
    {
        var repository = new InMemoryTeamActivityRepository();
        var activity = TeamActivityOf("Timski projekat");

        var outcome = await repository.AddAsync(activity);
        var result = await repository.ListAsync();

        Assert.That(outcome.Status, Is.EqualTo(TeamActivityAddStatus.Added));
        Assert.That(result.Activities, Has.Count.EqualTo(1));
        Assert.That(result.Activities[0].Id, Is.EqualTo(activity.Id));
        Assert.That(result.Activities[0].OfferingId, Is.EqualTo(activity.OfferingId));
    }

    [Test]
    public async Task AddAsync_RejectsActivityWithDuplicateIdWithoutChangingStoredState()
    {
        var repository = new InMemoryTeamActivityRepository();
        var id = Guid.NewGuid();
        var original = TeamActivity.TryCreate(id, Guid.NewGuid(), "Originalna", "Opis", Start, Start.AddDays(7)).TeamActivity!;
        var duplicate = TeamActivity.TryCreate(id, Guid.NewGuid(), "Duplikat", "Opis", Start, Start.AddDays(7)).TeamActivity!;
        await repository.AddAsync(original);

        var outcome = await repository.AddAsync(duplicate);

        Assert.That(outcome.Status, Is.EqualTo(TeamActivityAddStatus.DuplicateId));
        var result = await repository.ListAsync();
        Assert.That(result.Activities, Has.Count.EqualTo(1));
        Assert.That(result.Activities[0].Name, Is.EqualTo("Originalna"));
    }

    [Test]
    public async Task AddAsync_ReturnsInvalidActivityWhenActivityIsNull()
    {
        var repository = new InMemoryTeamActivityRepository();

        var outcome = await repository.AddAsync(null);

        Assert.That(outcome.Status, Is.EqualTo(TeamActivityAddStatus.InvalidActivity));
        Assert.That((await repository.ListAsync()).Activities, Is.Empty);
    }

    [Test]
    public async Task AddAsync_ReturnsCanceledInsteadOfThrowing()
    {
        var repository = new InMemoryTeamActivityRepository();
        using var source = new CancellationTokenSource();
        source.Cancel();

        var outcome = await repository.AddAsync(TeamActivityOf("Aktivnost"), source.Token);

        Assert.That(outcome.Status, Is.EqualTo(TeamActivityAddStatus.Canceled));
    }

    [Test]
    public async Task ListAsync_ReturnsCanceledInsteadOfThrowing()
    {
        var repository = new InMemoryTeamActivityRepository();
        using var source = new CancellationTokenSource();
        source.Cancel();

        var result = await repository.ListAsync(source.Token);

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(TeamActivityListStatus.Canceled));
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Activities, Is.Empty);
        });
    }

    [Test]
    public async Task AddAsync_StoresAllActivitiesAddedConcurrently()
    {
        var repository = new InMemoryTeamActivityRepository();
        var activities = Enumerable.Range(0, 64)
            .Select(index => TeamActivityOf($"Aktivnost {index}"))
            .ToArray();

        await Task.WhenAll(activities.Select(activity => Task.Run(() => repository.AddAsync(activity))));

        var result = await repository.ListAsync();
        Assert.That(result.Activities, Has.Count.EqualTo(activities.Length));
    }
}

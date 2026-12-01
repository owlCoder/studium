using Application.TeamActivities;
using Domain.TeamActivities;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class ListTeamActivitiesHandlerTests
{
    private static readonly Guid OfferingId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly DateTime Start = new(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc);

    private static TeamActivity TeamActivityOf(string name, DateTime start) =>
        TeamActivity.TryCreate(Guid.NewGuid(), OfferingId, name, "Opis", start, start.AddDays(7)).TeamActivity!;

    private static (ListTeamActivitiesHandler Handler, Mock<ITeamActivityRepository> Repository) Create(
        params TeamActivity[] activities)
    {
        IReadOnlyList<TeamActivity> list = activities;

        var repository = new Mock<ITeamActivityRepository>();
        repository.Setup(x => x.ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(TeamActivityListResult.Success(list));
        return (new ListTeamActivitiesHandler(repository.Object), repository);
    }

    [Test]
    public async Task HandleAsync_ReturnsAllActivitiesSortedByStartDate()
    {
        var (handler, _) = Create(
            TeamActivityOf("Kasnija", Start.AddDays(10)),
            TeamActivityOf("Ranija", Start));

        var result = await handler.HandleAsync();

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Activities.Select(x => x.Name), Is.EqualTo(new[] { "Ranija", "Kasnija" }));
    }

    [Test]
    public async Task HandleAsync_ReturnsEmptyCollectionWhenThereAreNoActivities()
    {
        var (handler, _) = Create();

        var result = await handler.HandleAsync();

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Activities, Is.Empty);
    }

    [Test]
    public async Task HandleAsync_MapsAllActivityFields()
    {
        var activity = TeamActivityOf("Timski projekat", Start);
        var (handler, _) = Create(activity);

        var result = await handler.HandleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.Activities[0].Id, Is.EqualTo(activity.Id));
            Assert.That(result.Activities[0].OfferingId, Is.EqualTo(activity.OfferingId));
            Assert.That(result.Activities[0].Name, Is.EqualTo(activity.Name));
            Assert.That(result.Activities[0].Description, Is.EqualTo(activity.Description));
            Assert.That(result.Activities[0].StartDate, Is.EqualTo(activity.StartDate));
            Assert.That(result.Activities[0].EndDate, Is.EqualTo(activity.EndDate));
        });
    }

    [Test]
    public async Task HandleAsync_ReturnsCanceledWhenStoreCancelsTheOperation()
    {
        var repository = new Mock<ITeamActivityRepository>();
        repository.Setup(x => x.ListAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(TeamActivityListResult.Canceled());
        var handler = new ListTeamActivitiesHandler(repository.Object);

        var result = await handler.HandleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(ListTeamActivitiesStatus.Canceled));
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Activities, Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_ForwardsCancellationToken()
    {
        var (handler, repository) = Create(TeamActivityOf("Aktivnost", Start));
        using var source = new CancellationTokenSource();

        await handler.HandleAsync(source.Token);

        repository.Verify(x => x.ListAsync(source.Token), Times.Once);
    }
}

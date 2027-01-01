using Application.Access;
using Application.Academic;
using Domain.Academic;
using Domain.Common;
using Infrastructure.Academic;
using NUnit.Framework;

namespace Tests.Academic;

[TestFixture]
public class OfferingSearchByStateTests
{
    private InMemoryCourseOfferingRepository _repository = null!;
    private SearchOfferingsByStateHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new InMemoryCourseOfferingRepository();
        _handler = new SearchOfferingsByStateHandler(_repository);
    }

    private static UserContext As(UserRole role) => new(Guid.NewGuid(), role);

    // Pravi izvođenje u traženom stanju (po potrebi arhivirano) i upisuje ga u repozitorijum
    private async Task<CourseOffering> AddOfferingAsync(OfferingState state, bool archived = false)
    {
        var created = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Assert.That(created.IsSuccess, Is.True, created.Error);
        var offering = created.Value!;

        if (state is OfferingState.Active or OfferingState.Completed)
        {
            Assert.That(offering.ChangeState(OfferingState.Active).IsSuccess, Is.True);
        }

        if (state == OfferingState.Completed)
        {
            Assert.That(offering.ChangeState(OfferingState.Completed).IsSuccess, Is.True);
        }

        if (archived)
        {
            Assert.That(offering.Archive().IsSuccess, Is.True);
        }

        Assert.That(await _repository.TryAddAsync(offering), Is.True);
        return offering;
    }

    private Task<Result<IReadOnlyList<CourseOffering>>> SearchAsync(
        OfferingState state, bool includeArchived = false) =>
        SearchAsUserAsync(TestUsers.Admin, state, includeArchived);

    private Task<Result<IReadOnlyList<CourseOffering>>> SearchAsUserAsync(
        UserContext user, OfferingState state, bool includeArchived = false) =>
        _handler.HandleAsync(new SearchOfferingsByStateQuery(user, state, includeArchived));

    // ---------- uspešni ishodi ----------

    [TestCase(OfferingState.InPreparation)]
    [TestCase(OfferingState.Active)]
    [TestCase(OfferingState.Completed)]
    public async Task Search_ReturnsOnlyOfferingsInChosenState(OfferingState state)
    {
        await AddOfferingAsync(OfferingState.InPreparation);
        await AddOfferingAsync(OfferingState.Active);
        await AddOfferingAsync(OfferingState.Completed);

        var result = await SearchAsync(state);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value!, Has.Count.EqualTo(1));
        Assert.That(result.Value![0].State, Is.EqualTo(state));
    }

    [Test]
    public async Task Search_ReturnsAllOfferingsInThatState()
    {
        await AddOfferingAsync(OfferingState.Active);
        await AddOfferingAsync(OfferingState.Active);
        await AddOfferingAsync(OfferingState.InPreparation);

        var result = await SearchAsync(OfferingState.Active);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value!, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task Search_ByDefault_ExcludesArchivedOfferings()
    {
        var open = await AddOfferingAsync(OfferingState.Completed);
        await AddOfferingAsync(OfferingState.Completed, archived: true);

        var result = await SearchAsync(OfferingState.Completed, includeArchived: false);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value!, Has.Count.EqualTo(1));
        Assert.That(result.Value![0].Id, Is.EqualTo(open.Id));
    }

    [Test]
    public async Task Search_WhenAskedToIncludeArchived_ReturnsThemToo()
    {
        await AddOfferingAsync(OfferingState.Completed);
        await AddOfferingAsync(OfferingState.Completed, archived: true);

        var result = await SearchAsync(OfferingState.Completed, includeArchived: true);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value!, Has.Count.EqualTo(2));
        Assert.That(result.Value!.Count(o => o.IsArchived), Is.EqualTo(1));
    }

    [Test]
    public async Task Search_NoOfferingsInState_ReturnsEmptyList_NotNull()
    {
        await AddOfferingAsync(OfferingState.InPreparation);

        var result = await SearchAsync(OfferingState.Completed);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value, Is.Not.Null);
        Assert.That(result.Value!, Is.Empty);
    }

    [Test]
    public async Task Search_EmptyRepository_ReturnsEmptyList()
    {
        var result = await SearchAsync(OfferingState.Active);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value!, Is.Empty);
    }

    // ---------- odbijeni ishodi ----------

    [Test]
    public async Task Search_UnknownState_IsRejected_WithClearMessage()
    {
        await AddOfferingAsync(OfferingState.Active);

        var result = await SearchAsync((OfferingState)99);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("Nepoznato stanje"));
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    public async Task Search_AsNonAdministrator_IsRejected(UserRole role)
    {
        await AddOfferingAsync(OfferingState.Active);

        var result = await SearchAsUserAsync(As(role), OfferingState.Active);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("administrator"));
    }



    [Test]
    public async Task Search_DoesNotChangeStoredOfferings()
    {
        var offering = await AddOfferingAsync(OfferingState.Active);

        await SearchAsync(OfferingState.Active);

        var stored = (await _repository.ListByIdAsync(offering.Id)).Single();
        Assert.That(stored.State, Is.EqualTo(OfferingState.Active));
        Assert.That(stored.IsArchived, Is.False);
    }

    [Test]
    public async Task Search_InvalidUser_IsRejected()
    {
        await AddOfferingAsync(OfferingState.Active);

        var result = await SearchAsUserAsync(new UserContext(Guid.Empty, UserRole.Administrator), OfferingState.Active);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Korisnik nije prijavljen."));
    }
}

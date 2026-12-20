using Application.Academic;
using Application.Access;
using Domain.Academic;
using Infrastructure.Academic;
using NUnit.Framework;

namespace Tests.Academic;

/// <summary>
/// ST-004: GetOfferingStatusesHandler – stanje izvođenja kroz veb ulaz.
/// Pozitivni, negativni i granični slučajevi; bez izuzetaka i bez null vrednosti.
/// </summary>
[TestFixture]
public sealed class OfferingStatusesHandlerTests
{
    private InMemoryCourseOfferingRepository _repository = new();
    private GetOfferingStatusesHandler _handler = new(new InMemoryCourseOfferingRepository());

    [SetUp]
    public void SetUp()
    {
        _repository = new InMemoryCourseOfferingRepository();
        _handler = new GetOfferingStatusesHandler(_repository);
    }

    private async Task<CourseOffering> AddOffering()
    {
        var offering = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()).Value!;
        await _repository.TryAddAsync(offering);
        return offering;
    }

    private static GetOfferingStatusesQuery Query(UserContext user, params Guid[] ids) => new(user, ids);

    // ---------- pozitivni ----------

    [Test]
    public async Task Admin_ExistingOffering_ReturnsItsState()
    {
        var offering = await AddOffering();

        var result = await _handler.HandleAsync(Query(TestUsers.Admin, offering.Id));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value!, Has.Count.EqualTo(1));
        Assert.That(result.Value![0].State, Is.EqualTo(OfferingState.InPreparation));
        Assert.That(result.Value![0].IsArchived, Is.False);
    }

    [Test]
    public async Task Admin_ArchivedOffering_ReturnsCompletedAndArchived()
    {
        var offering = await AddOffering();
        offering.ChangeState(OfferingState.Active);
        offering.ChangeState(OfferingState.Completed);
        offering.Archive();
        await _repository.UpdateAsync(offering);

        var result = await _handler.HandleAsync(Query(TestUsers.Admin, offering.Id));

        Assert.That(result.Value![0].State, Is.EqualTo(OfferingState.Completed));
        Assert.That(result.Value![0].IsArchived, Is.True);
    }

    [Test]
    public async Task Admin_SameOfferingTwice_ReturnsItOnce()
    {
        var offering = await AddOffering();

        var result = await _handler.HandleAsync(Query(TestUsers.Admin, offering.Id, offering.Id));

        Assert.That(result.Value!, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Admin_UnknownOffering_ReturnsEmptyListNotNull()
    {
        var result = await _handler.HandleAsync(Query(TestUsers.Admin, Guid.NewGuid()));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Not.Null);
        Assert.That(result.Value!, Is.Empty);
    }

    [Test]
    public async Task Admin_ExactlyMaxOfferings_IsAccepted()
    {
        var ids = Enumerable.Range(0, GetOfferingStatusesHandler.MaxOfferingsPerRequest)
            .Select(_ => Guid.NewGuid()).ToArray();

        var result = await _handler.HandleAsync(Query(TestUsers.Admin, ids));

        Assert.That(result.IsSuccess, Is.True);
    }

    // ---------- negativni ----------

    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    [TestCase(UserRole.Student)]
    public async Task NonAdmin_IsRejected(UserRole role)
    {
        var offering = await AddOffering();

        var result = await _handler.HandleAsync(Query(new UserContext(Guid.NewGuid(), role), offering.Id));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Samo administrator može videti stanje izvođenja."));
    }

    [Test]
    public async Task UserWithoutId_IsRejected()
    {
        var offering = await AddOffering();

        var result = await _handler.HandleAsync(
            Query(new UserContext(Guid.Empty, UserRole.Administrator), offering.Id));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Korisnik nije prijavljen."));
    }

    [Test]
    public async Task EmptyRequest_IsRejected()
    {
        var result = await _handler.HandleAsync(Query(TestUsers.Admin));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Navedite bar jedno izvođenje."));
    }

    [Test]
    public async Task EmptyGuid_IsRejected()
    {
        var result = await _handler.HandleAsync(Query(TestUsers.Admin, Guid.Empty));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Identifikator izvođenja nije ispravan."));
    }

    [Test]
    public async Task MoreThanMaxOfferings_IsRejected()
    {
        var ids = Enumerable.Range(0, GetOfferingStatusesHandler.MaxOfferingsPerRequest + 1)
            .Select(_ => Guid.NewGuid()).ToArray();

        var result = await _handler.HandleAsync(Query(TestUsers.Admin, ids));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Najviše 100 izvođenja po zahtevu."));
    }
}

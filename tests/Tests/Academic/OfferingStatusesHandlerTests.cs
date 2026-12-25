using Application.Academic;
using Application.Access;
using Domain.Academic;
using Domain.Common;
using Infrastructure.Academic;
using NUnit.Framework;

namespace Tests.Academic;

/// <summary>
/// ST-004: GetOfferingStatusesHandler – stanje izvođenja kroz veb ulaz.
/// Pozitivni, negativni i granični slučajevi; bez izuzetaka, bez null vrednosti i bez operatora !.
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

    // pravi izvođenje i upisuje ga; neuspeh se vraća kao Result, bez null
    private async Task<Result<CourseOffering>> AddOffering()
    {
        var created = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        if (created.Value is not CourseOffering offering)
        {
            return created;
        }

        var added = await _repository.TryAddAsync(offering);
        return added ? created : Result<CourseOffering>.Failure("Izvođenje nije upisano.");
    }

    private static GetOfferingStatusesQuery Query(UserContext user, params Guid[] ids) => new(user, ids);

    // lista iz rezultata; ako je nema, prazna lista (umesto null)
    private static IReadOnlyList<OfferingStatus> Statuses(Result<IReadOnlyList<OfferingStatus>> result) =>
        result.Value is IReadOnlyList<OfferingStatus> statuses ? statuses : Array.Empty<OfferingStatus>();

    // ---------- pozitivni ----------

    [Test]
    public async Task Admin_ExistingOffering_ReturnsItsState()
    {
        if ((await AddOffering()).Value is not CourseOffering offering)
        {
            Assert.Fail("Izvođenje za test nije napravljeno.");
            return;
        }

        var result = await _handler.HandleAsync(Query(TestUsers.Admin, offering.Id));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(Statuses(result), Is.EqualTo(new[]
        {
            new OfferingStatus(offering.Id, OfferingState.InPreparation, false)
        }));
    }

    [Test]
    public async Task Admin_ArchivedOffering_ReturnsCompletedAndArchived()
    {
        if ((await AddOffering()).Value is not CourseOffering offering)
        {
            Assert.Fail("Izvođenje za test nije napravljeno.");
            return;
        }

        Assert.That(offering.ChangeState(OfferingState.Active).IsSuccess, Is.True);
        Assert.That(offering.ChangeState(OfferingState.Completed).IsSuccess, Is.True);
        Assert.That(offering.Archive().IsSuccess, Is.True);
        Assert.That(await _repository.UpdateAsync(offering), Is.True);

        var result = await _handler.HandleAsync(Query(TestUsers.Admin, offering.Id));

        Assert.That(Statuses(result), Is.EqualTo(new[]
        {
            new OfferingStatus(offering.Id, OfferingState.Completed, true)
        }));
    }

    [Test]
    public async Task Admin_SameOfferingTwice_ReturnsItOnce()
    {
        if ((await AddOffering()).Value is not CourseOffering offering)
        {
            Assert.Fail("Izvođenje za test nije napravljeno.");
            return;
        }

        var result = await _handler.HandleAsync(Query(TestUsers.Admin, offering.Id, offering.Id));

        Assert.That(Statuses(result), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Admin_UnknownOffering_ReturnsEmptyList()
    {
        var result = await _handler.HandleAsync(Query(TestUsers.Admin, Guid.NewGuid()));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.InstanceOf<IReadOnlyList<OfferingStatus>>());
        Assert.That(Statuses(result), Is.Empty);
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
        if ((await AddOffering()).Value is not CourseOffering offering)
        {
            Assert.Fail("Izvođenje za test nije napravljeno.");
            return;
        }

        var result = await _handler.HandleAsync(Query(new UserContext(Guid.NewGuid(), role), offering.Id));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Samo administrator može videti stanje izvođenja."));
    }

    [Test]
    public async Task UserWithoutId_IsRejected()
    {
        if ((await AddOffering()).Value is not CourseOffering offering)
        {
            Assert.Fail("Izvođenje za test nije napravljeno.");
            return;
        }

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

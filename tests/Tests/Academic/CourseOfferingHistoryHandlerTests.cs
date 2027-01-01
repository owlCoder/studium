using Application.Academic;
using Application.Access;
using Domain.Academic;
using Domain.Common;
using Infrastructure.Academic;
using NUnit.Framework;

namespace Tests.Academic;

/// <summary>
/// ST-004: ListCourseOfferingsHandler – istorija izvođenja jednog predmeta.
/// Pozitivni, negativni i granični slučajevi; bez izuzetaka, bez null vrednosti i bez operatora !.
/// </summary>
[TestFixture]
public sealed class CourseOfferingHistoryHandlerTests
{
    // Zamena za repozitorijum: vraća izvođenja traženog predmeta iz liste.
    private sealed class FakeHistoryReader : ICourseOfferingHistoryReader
    {
        private readonly List<CourseOffering> _offerings = new();

        public void Add(CourseOffering offering) => _offerings.Add(offering);

        public Task<IReadOnlyList<CourseOffering>> ListByCourseAsync(
            Guid courseId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CourseOffering>>(
                _offerings.Where(offering => offering.CourseId == courseId).ToList());
    }

    private static readonly DateTime Start2025 = new(2025, 10, 1);
    private static readonly DateTime Start2026 = new(2026, 10, 1);

    private FakeHistoryReader _offerings = new();
    private InMemoryAcademicYearRepository _years = new();
    private ListCourseOfferingsHandler _handler = new(new FakeHistoryReader(), new InMemoryAcademicYearRepository());

    [SetUp]
    public void SetUp()
    {
        _offerings = new FakeHistoryReader();
        _years = new InMemoryAcademicYearRepository();
        _handler = new ListCourseOfferingsHandler(_offerings, _years);
    }

    // upisuje godinu; vraća Guid.Empty ako nije uspelo
    private async Task<Guid> AddYear(string label, DateTime startsAt)
    {
        var created = AcademicYear.Create(Guid.NewGuid(), label, startsAt, startsAt.AddYears(1).AddDays(-1));
        if (created.Value is not AcademicYear year)
        {
            return Guid.Empty;
        }

        return await _years.TryAddAsync(year) ? year.Id : Guid.Empty;
    }

    private Result<CourseOffering> AddOffering(Guid courseId, Guid yearId)
    {
        var created = CourseOffering.Create(Guid.NewGuid(), courseId, yearId);
        if (created.Value is CourseOffering offering)
        {
            _offerings.Add(offering);
        }

        return created;
    }

    private static ListCourseOfferingsQuery Query(UserContext user, Guid courseId) => new(user, courseId);

    // lista iz rezultata; ako je nema, prazna lista (umesto null)
    private static IReadOnlyList<CourseOfferingHistoryItem> History(
        Result<IReadOnlyList<CourseOfferingHistoryItem>> result) =>
        result.Value is IReadOnlyList<CourseOfferingHistoryItem> history
            ? history
            : Array.Empty<CourseOfferingHistoryItem>();

    // ---------- pozitivni ----------

    [Test]
    public async Task Admin_CourseInTwoYears_ReturnsNewestYearFirst()
    {
        var courseId = Guid.NewGuid();
        var year2025 = await AddYear("2025/2026", Start2025);
        var year2026 = await AddYear("2026/2027", Start2026);
        if (AddOffering(courseId, year2025).Value is not CourseOffering older
            || AddOffering(courseId, year2026).Value is not CourseOffering newer)
        {
            Assert.Fail("Izvođenja za test nisu napravljena.");
            return;
        }

        var result = await _handler.HandleAsync(Query(TestUsers.Admin, courseId));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(History(result), Is.EqualTo(new[]
        {
            new CourseOfferingHistoryItem(newer.Id, year2026, "2026/2027", Start2026, OfferingState.InPreparation, false),
            new CourseOfferingHistoryItem(older.Id, year2025, "2025/2026", Start2025, OfferingState.InPreparation, false)
        }));
    }

    [Test]
    public async Task Admin_ArchivedOffering_IsIncludedAsCompletedAndArchived()
    {
        var courseId = Guid.NewGuid();
        var yearId = await AddYear("2025/2026", Start2025);
        if (AddOffering(courseId, yearId).Value is not CourseOffering offering)
        {
            Assert.Fail("Izvođenje za test nije napravljeno.");
            return;
        }

        Assert.That(offering.ChangeState(OfferingState.Active).IsSuccess, Is.True);
        Assert.That(offering.ChangeState(OfferingState.Completed).IsSuccess, Is.True);
        Assert.That(offering.Archive().IsSuccess, Is.True);

        var result = await _handler.HandleAsync(Query(TestUsers.Admin, courseId));

        Assert.That(History(result), Is.EqualTo(new[]
        {
            new CourseOfferingHistoryItem(offering.Id, yearId, "2025/2026", Start2025, OfferingState.Completed, true)
        }));
    }

    [Test]
    public async Task Admin_OfferingsOfOtherCourse_AreNotIncluded()
    {
        var courseId = Guid.NewGuid();
        var yearId = await AddYear("2025/2026", Start2025);
        AddOffering(Guid.NewGuid(), yearId);

        var result = await _handler.HandleAsync(Query(TestUsers.Admin, courseId));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(History(result), Is.Empty);
    }

    [Test]
    public async Task Admin_CourseWithoutOfferings_ReturnsEmptyList()
    {
        var result = await _handler.HandleAsync(Query(TestUsers.Admin, Guid.NewGuid()));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.InstanceOf<IReadOnlyList<CourseOfferingHistoryItem>>());
        Assert.That(History(result), Is.Empty);
    }

    [Test]
    public async Task Admin_OfferingWithUnknownYear_IsShownLastAsUnknownYear()
    {
        var courseId = Guid.NewGuid();
        var yearId = await AddYear("2025/2026", Start2025);
        var unknownYearId = Guid.NewGuid();
        if (AddOffering(courseId, yearId).Value is not CourseOffering known
            || AddOffering(courseId, unknownYearId).Value is not CourseOffering unknown)
        {
            Assert.Fail("Izvođenja za test nisu napravljena.");
            return;
        }

        var result = await _handler.HandleAsync(Query(TestUsers.Admin, courseId));

        Assert.That(History(result), Is.EqualTo(new[]
        {
            new CourseOfferingHistoryItem(known.Id, yearId, "2025/2026", Start2025, OfferingState.InPreparation, false),
            new CourseOfferingHistoryItem(unknown.Id, unknownYearId, "Nepoznata godina", DateTime.MinValue, OfferingState.InPreparation, false)
        }));
    }

    // ---------- negativni ----------

    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    [TestCase(UserRole.Student)]
    public async Task NonAdmin_IsRejected(UserRole role)
    {
        var result = await _handler.HandleAsync(Query(new UserContext(Guid.NewGuid(), role), Guid.NewGuid()));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Samo administrator može videti istoriju izvođenja predmeta."));
    }

    [Test]
    public async Task UserWithoutId_IsRejected()
    {
        var result = await _handler.HandleAsync(
            Query(new UserContext(Guid.Empty, UserRole.Administrator), Guid.NewGuid()));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Korisnik nije prijavljen."));
    }

    [Test]
    public async Task EmptyCourseId_IsRejected()
    {
        var result = await _handler.HandleAsync(Query(TestUsers.Admin, Guid.Empty));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Identifikator predmeta nije ispravan."));
    }
}

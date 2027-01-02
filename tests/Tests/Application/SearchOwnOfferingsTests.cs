using Application.Access;
using Application.Search;
using Domain.Search;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// US-18: student u pretrazi vidi samo sadržaj izvođenja na kojima ima aktivan upis.
/// </summary>
[TestFixture]
public sealed class SearchOwnOfferingsTests
{
    private static readonly Guid MyOffering = Guid.NewGuid();
    private static readonly Guid OtherOffering = Guid.NewGuid();
    private static readonly UserContext Student = new(Guid.NewGuid(), UserRole.Student);

    /// <summary>Lažna pravila: student vidi objavljeno samo na izvođenjima gde je upisan.</summary>
    private sealed class EnrollmentPolicy : IContentAccessPolicy
    {
        public HashSet<Guid> ActiveEnrollments { get; } = new();

        public Task<bool> CanViewAsync(
            UserContext user, Guid offeringId, ContentState state, CancellationToken cancellationToken = default) =>
            Task.FromResult(
                user.Role != UserRole.Student ||
                (state == ContentState.Published && ActiveEnrollments.Contains(offeringId)));
    }

    /// <summary>Lažni izvor materijala koji pamti koliko je puta pozvan.</summary>
    private sealed class FakeMaterials : ISearchableContentSource
    {
        private readonly List<SearchableItem> _items = new()
        {
            new(Guid.NewGuid(), ContentType.Material, MyOffering, "Kolokvijum - moj predmet", "Opis", ContentState.Published),
            new(Guid.NewGuid(), ContentType.Material, OtherOffering, "Kolokvijum - tuđi predmet", "Opis", ContentState.Published)
        };

        public ContentType Type => ContentType.Material;
        public int Calls { get; private set; }

        public Task<IReadOnlyList<SearchableItem>> SearchAsync(
            string text, Guid? offeringId, CancellationToken cancellationToken = default)
        {
            Calls++;
            IReadOnlyList<SearchableItem> found = _items
                .Where(i => i.Title.Contains(text, StringComparison.OrdinalIgnoreCase))
                .Where(i => offeringId is null || i.OfferingId == offeringId)
                .ToList();
            return Task.FromResult(found);
        }
    }

    private EnrollmentPolicy _policy = null!;
    private FakeMaterials _materials = null!;
    private SearchContentHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _policy = new EnrollmentPolicy();
        _policy.ActiveEnrollments.Add(MyOffering);
        _materials = new FakeMaterials();
        _handler = new SearchContentHandler(new[] { _materials }, _policy);
    }

    [Test]
    public async Task Student_SeesOnlyEnrolledOffering()
    {
        var result = await _handler.HandleAsync(new SearchContentRequest(Student, "kolokvijum"));

        Assert.Multiple(() =>
        {
            Assert.That(result.TotalCount, Is.EqualTo(1));
            Assert.That(result.Items.Single().Title, Is.EqualTo("Kolokvijum - moj predmet"));
        });
    }

    [Test]
    public async Task Student_NotEnrolledAnywhere_GetsNothing()
    {
        _policy.ActiveEnrollments.Clear();

        var result = await _handler.HandleAsync(new SearchContentRequest(Student, "kolokvijum"));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.TotalCount, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task Student_AfterEnrollmentEnds_NoLongerSeesThatOffering()
    {
        var before = await _handler.HandleAsync(new SearchContentRequest(Student, "kolokvijum"));

        _policy.ActiveEnrollments.Remove(MyOffering);
        var after = await _handler.HandleAsync(new SearchContentRequest(Student, "kolokvijum"));

        Assert.Multiple(() =>
        {
            Assert.That(before.TotalCount, Is.EqualTo(1));
            Assert.That(after.TotalCount, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task Student_SearchingForeignOffering_GetsNothingWithoutReadingSources()
    {
        var result = await _handler.HandleAsync(
            new SearchContentRequest(Student, "kolokvijum", OtherOffering));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.TotalCount, Is.EqualTo(0));
            Assert.That(_materials.Calls, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task Student_SearchingOwnOffering_GetsItsContent()
    {
        var result = await _handler.HandleAsync(
            new SearchContentRequest(Student, "kolokvijum", MyOffering));

        Assert.That(result.Items.Single().Title, Is.EqualTo("Kolokvijum - moj predmet"));
    }
}

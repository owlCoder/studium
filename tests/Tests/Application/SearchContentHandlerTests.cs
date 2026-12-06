using Application.Access;
using Application.Search;
using Domain.Search;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class SearchContentHandlerTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly UserContext Teacher = new(Guid.NewGuid(), UserRole.Teacher);
    private static readonly UserContext Student = new(Guid.NewGuid(), UserRole.Student);

    private static SearchableItem Item(ContentType type, string title, ContentState state) =>
        new(Guid.NewGuid(), type, OfferingId, title, "Opis: " + title, state);

    /// <summary>Lažni izvor koji vraća zadate stavke i pamti da li je pozvan.</summary>
    private sealed class FakeSource : ISearchableContentSource
    {
        private readonly IReadOnlyList<SearchableItem> _items;
        public ContentType Type { get; }
        public int Calls { get; private set; }

        public FakeSource(ContentType type, params SearchableItem[] items)
        {
            Type = type;
            _items = items;
        }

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

    /// <summary>Lažna pravila: nastavnik vidi sve, student samo objavljeno.</summary>
    private static Mock<IContentAccessPolicy> DraftsOnlyForStaff()
    {
        var access = new Mock<IContentAccessPolicy>();
        access
            .Setup(a => a.CanViewAsync(It.IsAny<UserContext>(), It.IsAny<Guid>(), It.IsAny<ContentState>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserContext u, Guid _, ContentState s, CancellationToken _) =>
                u.Role != UserRole.Student || s == ContentState.Published);
        return access;
    }

    private static (SearchContentHandler Handler, FakeSource Materials, FakeSource Assignments) Create(Mock<IContentAccessPolicy> access)
    {
        var materials = new FakeSource(ContentType.Material,
            Item(ContentType.Material, "Priprema za kolokvijum", ContentState.Published));
        var assignments = new FakeSource(ContentType.Assignment,
            Item(ContentType.Assignment, "Kolokvijum 1 (nacrt)", ContentState.Draft),
            Item(ContentType.Assignment, "Domaći zadatak", ContentState.Published));
        return (new SearchContentHandler(new[] { materials, assignments }, access.Object), materials, assignments);
    }

    [Test]
    public async Task HandleAsync_Teacher_FindsOwnDraft()
    {
        var (handler, _, _) = Create(DraftsOnlyForStaff());

        var result = await handler.HandleAsync(new SearchContentRequest(Teacher, "kolokvijum"));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.TotalCount, Is.EqualTo(2));
            Assert.That(result.Items.Select(i => i.Title), Does.Contain("Kolokvijum 1 (nacrt)"));
        });
    }

    [Test]
    public async Task HandleAsync_Student_DoesNotSeeDraftEvenInCount()
    {
        var (handler, _, _) = Create(DraftsOnlyForStaff());

        var result = await handler.HandleAsync(new SearchContentRequest(Student, "kolokvijum"));

        Assert.Multiple(() =>
        {
            Assert.That(result.TotalCount, Is.EqualTo(1));
            Assert.That(result.Items.Single().Title, Is.EqualTo("Priprema za kolokvijum"));
        });
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task HandleAsync_EmptyText_ReturnsReasonWithoutReadingSources(string text)
    {
        var (handler, materials, assignments) = Create(DraftsOnlyForStaff());

        var result = await handler.HandleAsync(new SearchContentRequest(Student, text));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Error, Is.EqualTo("Upit za pretragu ne sme biti prazan."));
            Assert.That(result.TotalCount, Is.EqualTo(0));
            Assert.That(materials.Calls + assignments.Calls, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task HandleAsync_MissingUser_ReturnsReason()
    {
        var (handler, _, _) = Create(DraftsOnlyForStaff());

        var result = await handler.HandleAsync(new SearchContentRequest(null, "kolokvijum"));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Error, Is.EqualTo("Korisnik mora biti zadat."));
        });
    }

    [Test]
    public async Task HandleAsync_AsksAccessOncePerOfferingAndState()
    {
        var access = DraftsOnlyForStaff();
        var (handler, _, _) = Create(access);

        await handler.HandleAsync(new SearchContentRequest(Teacher, "a"));

        access.Verify(
            a => a.CanViewAsync(It.IsAny<UserContext>(), OfferingId, ContentState.Published, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}

using Application.Access;
using Application.Search;
using Domain.Search;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-018, sprint 3 US-05: rezultati pretrage po stranama od najviše 20,
/// uz ukupan broj pogodaka koji broji samo ono što korisnik sme da vidi.
/// </summary>
[TestFixture]
public sealed class SearchPagingTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly UserContext Student = new(Guid.NewGuid(), UserRole.Student);

    /// <summary>Lažni izvor koji vraća zadate stavke koje sadrže traženi tekst.</summary>
    private sealed class FakeSource : ISearchableContentSource
    {
        private readonly IReadOnlyList<SearchableItem> _items;
        public ContentType Type => ContentType.Material;

        public FakeSource(IReadOnlyList<SearchableItem> items) => _items = items;

        public Task<IReadOnlyList<SearchableItem>> SearchAsync(
            string text, Guid? offeringId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<SearchableItem> found = _items
                .Where(i => i.Title.Contains(text, StringComparison.OrdinalIgnoreCase))
                .ToList();
            return Task.FromResult(found);
        }
    }

    /// <summary>25 objavljenih materijala i 5 nacrta; student vidi samo objavljene.</summary>
    private static SearchContentHandler CreateHandler()
    {
        var items = Enumerable.Range(1, 25)
            .Select(n => new SearchableItem(Guid.NewGuid(), ContentType.Material, OfferingId,
                $"Tema {n:00}", "Opis", ContentState.Published))
            .Concat(Enumerable.Range(1, 5)
                .Select(n => new SearchableItem(Guid.NewGuid(), ContentType.Material, OfferingId,
                    $"Tema nacrt {n}", "Opis", ContentState.Draft)))
            .ToList();

        var access = new Mock<IContentAccessPolicy>();
        access
            .Setup(a => a.CanViewAsync(It.IsAny<UserContext>(), It.IsAny<Guid>(), It.IsAny<ContentState>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserContext _, Guid _, ContentState state, CancellationToken _) =>
                state == ContentState.Published);

        return new SearchContentHandler(new[] { new FakeSource(items) }, access.Object);
    }

    [Test]
    public async Task FirstPage_HasAtMost20Items_AndTotalOfVisible()
    {
        var result = await CreateHandler().HandleAsync(new SearchContentRequest(Student, "tema"));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Items, Has.Count.EqualTo(20));
            Assert.That(result.TotalCount, Is.EqualTo(25));
            Assert.That(result.Page, Is.EqualTo(1));
            Assert.That(result.HasNextPage, Is.True);
        });
    }

    [Test]
    public async Task SecondPage_HasRestOfItems_AndNoNextPage()
    {
        var result = await CreateHandler().HandleAsync(new SearchContentRequest(Student, "tema", Page: 2));

        Assert.Multiple(() =>
        {
            Assert.That(result.Items, Has.Count.EqualTo(5));
            Assert.That(result.TotalCount, Is.EqualTo(25));
            Assert.That(result.HasNextPage, Is.False);
            Assert.That(result.Items.Select(i => i.Title), Does.Not.Contain("Tema nacrt 1"));
        });
    }

    [Test]
    public async Task PageAfterLast_ReturnsEmptyListWithoutError()
    {
        var result = await CreateHandler().HandleAsync(new SearchContentRequest(Student, "tema", Page: 3));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Items, Is.Empty);
            Assert.That(result.TotalCount, Is.EqualTo(25));
        });
    }

    [Test]
    public async Task HugePageNumber_ReturnsEmptyListWithoutError()
    {
        var result = await CreateHandler().HandleAsync(new SearchContentRequest(Student, "tema", Page: int.MaxValue));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Items, Is.Empty);
        });
    }

    [TestCase(0)]
    [TestCase(-1)]
    public async Task PageBelowOne_ReturnsReason(int page)
    {
        var result = await CreateHandler().HandleAsync(new SearchContentRequest(Student, "tema", Page: page));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Error, Is.EqualTo("Broj strane mora biti 1 ili veći."));
        });
    }
}

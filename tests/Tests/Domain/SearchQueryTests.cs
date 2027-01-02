using NUnit.Framework;
using Domain.Search;

namespace Tests.Domain;

[TestFixture]
public sealed class SearchQueryTests
{
    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public void TryCreate_BlankText_FailsWithReason(string? text)
    {
        var ok = SearchQuery.TryCreate(text, null, null, out var query, out var error);

        Assert.Multiple(() =>
        {
            Assert.That(ok, Is.False);
            Assert.That(query, Is.Null);
            Assert.That(error, Is.EqualTo("Upit za pretragu ne sme biti prazan."));
        });
    }

    [Test]
    public void TryCreate_TrimsText()
    {
        SearchQuery.TryCreate("  kolokvijum  ", null, null, out var query, out _);

        Assert.That(query!.Text, Is.EqualTo("kolokvijum"));
    }

    [Test]
    public void TryCreate_WithoutTypes_SearchesAllTypes()
    {
        SearchQuery.TryCreate("kolokvijum", null, null, out var query, out _);

        Assert.That(query!.Types, Is.EquivalentTo(Enum.GetValues<ContentType>()));
    }

    [Test]
    public void TryCreate_WithTypes_SearchesOnlySelectedTypes()
    {
        SearchQuery.TryCreate("kolokvijum", null, new[] { ContentType.Material }, out var query, out _);

        Assert.Multiple(() =>
        {
            Assert.That(query!.Includes(ContentType.Material), Is.True);
            Assert.That(query.Includes(ContentType.Assignment), Is.False);
        });
    }

    [Test]
    public void TryCreate_EmptyOffering_FailsWithReason()
    {
        var ok = SearchQuery.TryCreate("kolokvijum", Guid.Empty, null, out _, out var error);

        Assert.Multiple(() =>
        {
            Assert.That(ok, Is.False);
            Assert.That(error, Is.EqualTo("Izvođenje mora biti zadato ili izostavljeno."));
        });
    }

    [Test]
    public void TryCreate_UnknownType_FailsWithReason()
    {
        var ok = SearchQuery.TryCreate("kolokvijum", null, new[] { (ContentType)99 }, out _, out var error);

        Assert.Multiple(() =>
        {
            Assert.That(ok, Is.False);
            Assert.That(error, Is.EqualTo("Nepoznata vrsta sadržaja."));
        });
    }
}

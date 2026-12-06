using NUnit.Framework;
using Domain.Materials;

namespace Tests.Domain;

/// <summary>
/// ST-009, US-03: domenski model spoljne veze. Model samo dodeljuje podatke (ADR-0005);
/// pravila adrese i identifikatora testira <c>MaterialExternalLinkRulesTests</c>.
/// </summary>
[TestFixture]
public sealed class MaterialExternalLinkTests
{
    [Test]
    public void Constructor_CreatesLinkBoundToMaterial()
    {
        var id = Guid.NewGuid();
        var materialId = Guid.NewGuid();

        var link = new MaterialExternalLink(id, materialId, "https://example.org/predavanje-1");

        Assert.Multiple(() =>
        {
            Assert.That(link.Id, Is.EqualTo(id));
            Assert.That(link.MaterialId, Is.EqualTo(materialId));
            Assert.That(link.Url, Is.EqualTo(new Uri("https://example.org/predavanje-1")));
        });
    }

    [Test]
    public void Constructor_TrimsSurroundingWhitespaceFromUrl()
    {
        var link = new MaterialExternalLink(Guid.NewGuid(), Guid.NewGuid(), "  https://example.org/a  ");

        Assert.That(link.Url.AbsoluteUri, Is.EqualTo("https://example.org/a"));
    }

    [Test]
    public void Constructor_PreservesQueryAndFragment()
    {
        var link = new MaterialExternalLink(
            Guid.NewGuid(), Guid.NewGuid(), "https://example.org/video?t=120#deo-2");

        Assert.Multiple(() =>
        {
            Assert.That(link.Url.Query, Is.EqualTo("?t=120"));
            Assert.That(link.Url.Fragment, Is.EqualTo("#deo-2"));
        });
    }

    [Test]
    public void Constructor_AcceptsMinimalAbsoluteUrl()
    {
        var link = new MaterialExternalLink(Guid.NewGuid(), Guid.NewGuid(), "http://a");

        Assert.That(link.Url.Host, Is.EqualTo("a"));
    }

    [TestCase("https://example.org", "https")]
    [TestCase("http://example.org", "http")]
    [TestCase("HTTPS://Example.org/Predavanje", "https")]
    public void Constructor_AcceptsHttpAndHttpsRegardlessOfCase(string url, string expectedScheme)
    {
        var link = new MaterialExternalLink(Guid.NewGuid(), Guid.NewGuid(), url);

        Assert.That(link.Url.Scheme, Is.EqualTo(expectedScheme));
    }

    // Model bez provera: ne baca izuzetak ni za neproverene podatke.

    [Test]
    public void EmptyConstructor_CreatesEmptyLink()
    {
        var link = new MaterialExternalLink();

        Assert.Multiple(() =>
        {
            Assert.That(link.Id, Is.EqualTo(Guid.Empty));
            Assert.That(link.MaterialId, Is.EqualTo(Guid.Empty));
            Assert.That(link.Url, Is.EqualTo(MaterialExternalLink.EmptyUrl));
        });
    }

    [TestCase("")]
    [TestCase("www.example.org")]
    public void Constructor_UnparsableUrl_StoresEmptyUrlWithoutThrowing(string url)
    {
        var link = new MaterialExternalLink(Guid.NewGuid(), Guid.NewGuid(), url);

        Assert.That(link.Url, Is.EqualTo(MaterialExternalLink.EmptyUrl));
    }

    [Test]
    public void Constructor_NullUrl_StoresEmptyUrlWithoutThrowing()
    {
        var link = new MaterialExternalLink(Guid.NewGuid(), Guid.NewGuid(), null);

        Assert.That(link.Url, Is.EqualTo(MaterialExternalLink.EmptyUrl));
    }
}

using Application.Materials;
using Domain.Materials;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-009, US-03: pravila spoljne veze, preseljena iz domenskog modela (ADR-0005).
/// Ista pravila i iste poruke kao ranije u konstruktoru <see cref="MaterialExternalLink"/>.
/// </summary>
[TestFixture]
public sealed class MaterialExternalLinkRulesTests
{
    private static void AssertInvalid<T>(MaterialResult<T> result, string expectedMessagePart)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("veza.validacija"));
            Assert.That(result.Error.Message, Does.Contain(expectedMessagePart));
            Assert.That(result.Error.Message, Does.Not.Contain("(Parameter"));
            Assert.That(result.Value, Is.Not.Null);
        });
    }

    // Pozitivno ponašanje

    [Test]
    public void Create_ValidData_CreatesLinkBoundToMaterial()
    {
        var id = Guid.NewGuid();
        var materialId = Guid.NewGuid();

        var result = MaterialExternalLinkRules.Create(id, materialId, "https://example.org/predavanje-1");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Error.Code, Is.Empty);
            Assert.That(result.Value.Id, Is.EqualTo(id));
            Assert.That(result.Value.MaterialId, Is.EqualTo(materialId));
            Assert.That(result.Value.Url, Is.EqualTo(new Uri("https://example.org/predavanje-1")));
        });
    }

    [Test]
    public void Create_TrimsSurroundingWhitespaceFromUrl()
    {
        var result = MaterialExternalLinkRules.Create(Guid.NewGuid(), Guid.NewGuid(), "  https://example.org/a  ");

        Assert.That(result.Value.Url.AbsoluteUri, Is.EqualTo("https://example.org/a"));
    }

    [Test]
    public void Create_PreservesQueryAndFragment()
    {
        var result = MaterialExternalLinkRules.Create(
            Guid.NewGuid(), Guid.NewGuid(), "https://example.org/video?t=120#deo-2");

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Url.Query, Is.EqualTo("?t=120"));
            Assert.That(result.Value.Url.Fragment, Is.EqualTo("#deo-2"));
        });
    }

    [TestCase("https://example.org", "https")]
    [TestCase("http://example.org", "http")]
    [TestCase("HTTPS://Example.org/Predavanje", "https")]
    public void ValidateUrl_AcceptsHttpAndHttpsRegardlessOfCase(string url, string expectedScheme)
    {
        var result = MaterialExternalLinkRules.ValidateUrl(url);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Scheme, Is.EqualTo(expectedScheme));
        });
    }

    // Negativno ponašanje

    [Test]
    public void Create_RejectsEmptyId()
    {
        AssertInvalid(
            MaterialExternalLinkRules.Create(Guid.Empty, Guid.NewGuid(), "https://example.org"),
            "Identifikator veze mora biti zadat.");
    }

    [Test]
    public void Create_RejectsEmptyMaterial()
    {
        AssertInvalid(
            MaterialExternalLinkRules.Create(Guid.NewGuid(), Guid.Empty, "https://example.org"),
            "Materijal mora biti zadat.");
    }

    [TestCase("example.org/predavanje")]
    [TestCase("www.example.org")]
    [TestCase("materijali/predavanje-1")]
    [TestCase("/materijali/predavanje-1")]
    [TestCase("https://")]
    [TestCase("https:example.org")]
    [TestCase("https:/example.org")]
    [TestCase("https:///example.org")]
    [TestCase("https://exa mple.org")]
    [TestCase("nije adresa")]
    public void ValidateUrl_RejectsIncompleteOrMalformedUrl(string url)
    {
        AssertInvalid(MaterialExternalLinkRules.ValidateUrl(url), "Adresa veze mora");
    }

    [TestCase("javascript:alert(1)")]
    [TestCase("mailto:nastavnik@example.org")]
    [TestCase("ftp://example.org/predavanje.pdf")]
    [TestCase("file:///C:/materijali/predavanje.pdf")]
    [TestCase("data:text/html,<b>x</b>")]
    public void ValidateUrl_RejectsNonWebScheme(string url)
    {
        AssertInvalid(MaterialExternalLinkRules.ValidateUrl(url), "http:// ili https://");
    }

    [Test]
    public void ValidateUrl_RejectedUrlExplainsExpectedFormat()
    {
        AssertInvalid(MaterialExternalLinkRules.ValidateUrl("www.example.org"), "https://");
    }

    [Test]
    public void Create_InvalidUrl_ReturnsEmptyLinkAsFallback()
    {
        var result = MaterialExternalLinkRules.Create(Guid.NewGuid(), Guid.NewGuid(), "www.example.org");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Value.Id, Is.EqualTo(Guid.Empty));
            Assert.That(result.Value.Url, Is.EqualTo(MaterialExternalLink.EmptyUrl));
        });
    }

    // Granično ponašanje

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void ValidateUrl_RejectsBlankUrl(string? url)
    {
        AssertInvalid(MaterialExternalLinkRules.ValidateUrl(url), "Adresa veze je obavezna.");
    }

    [Test]
    public void ValidateUrl_AcceptsMinimalAbsoluteUrl()
    {
        var result = MaterialExternalLinkRules.ValidateUrl("http://a");

        Assert.That(result.Value.Host, Is.EqualTo("a"));
    }

    [Test]
    public void Create_EmptyIdIsCheckedBeforeAddress()
    {
        AssertInvalid(
            MaterialExternalLinkRules.Create(Guid.Empty, Guid.Empty, "www.example.org"),
            "Identifikator veze mora biti zadat.");
    }
}

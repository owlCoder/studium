using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// ST-009, US-03: konzolno polje za unos spoljne veze materijala.
/// Polje vraća <see cref="MaterialResult{TValue}"/>, bez <c>null</c> i bez izuzetaka (ADR-0005).
/// </summary>
[TestFixture]
public sealed class ExternalLinkFieldTests
{
    private static readonly Guid MaterialId = Guid.NewGuid();

    private static (MaterialResult<MaterialExternalLink> Result, string Output) Run(string userInput, Guid? materialId = null)
    {
        var output = new StringWriter();
        var field = new ExternalLinkField(new StringReader(userInput), output);

        var result = field.Read(materialId ?? MaterialId);
        return (result, output.ToString());
    }

    private static void AssertFailure(MaterialResult<MaterialExternalLink> result, string code, string message)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo(code));
            Assert.That(result.Error.Message, Is.EqualTo(message));
            Assert.That(result.Value, Is.Not.Null);
            Assert.That(result.Value.Id, Is.EqualTo(Guid.Empty));
        });
    }

    // Pozitivno ponašanje

    [Test]
    public void Read_ReturnsLinkBoundToMaterial()
    {
        var (result, output) = Run("https://example.org/predavanje-1\n");

        Assert.That(result.IsSuccess, Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.Empty);
            Assert.That(result.Value.MaterialId, Is.EqualTo(MaterialId));
            Assert.That(result.Value.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(result.Value.Url.AbsoluteUri, Is.EqualTo("https://example.org/predavanje-1"));
            Assert.That(output, Does.Contain(ExternalLinkField.Prompt));
            Assert.That(output, Does.Contain("Uneta veza: https://example.org/predavanje-1"));
        });
    }

    [Test]
    public void Read_TrimsSurroundingWhitespace()
    {
        var (result, _) = Run("   https://example.org/a   \n");

        Assert.That(result.Value.Url.AbsoluteUri, Is.EqualTo("https://example.org/a"));
    }

    [Test]
    public void Read_AcceptsHttpAddress()
    {
        var (result, _) = Run("http://example.org\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Url.Scheme, Is.EqualTo("http"));
        });
    }

    [TestCase("www.example.org")]
    [TestCase("https://")]
    [TestCase("javascript:alert(1)")]
    public void Read_InvalidAddressExplainsReasonAndAsksAgain(string invalid)
    {
        var (result, output) = Run($"{invalid}\nhttps://example.org/video\n");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Url.AbsoluteUri, Is.EqualTo("https://example.org/video"));
            Assert.That(output, Does.Contain("Veza nije prihvaćena:"));
            Assert.That(CountOccurrences(output, ExternalLinkField.Prompt), Is.EqualTo(2));
        });
    }

    // Negativno ponašanje

    [TestCase("\n")]
    [TestCase("   \n")]
    public void Read_EmptyInput_ReturnsNotEnteredFailure(string userInput)
    {
        var (result, output) = Run(userInput);

        AssertFailure(result, ExternalLinkField.NotEnteredCode, "Veza nije dodata.");
        Assert.That(output, Does.Contain("Veza nije dodata."));
    }

    [Test]
    public void Read_EndOfInput_ReturnsInputEndedFailure()
    {
        var (result, output) = Run(string.Empty);

        AssertFailure(result, ExternalLinkField.InputEndedCode, "Unos je prekinut. Veza nije dodata.");
        Assert.That(output, Does.Contain("Unos je prekinut. Veza nije dodata."));
    }

    [Test]
    public void Read_ErrorMessageDoesNotShowTechnicalParameterName()
    {
        var (_, output) = Run("www.example.org\n\n");

        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("https://"));
            Assert.That(output, Does.Not.Contain("(Parameter"));
        });
    }

    [Test]
    public void Read_InvalidAddressThenEmptyInput_ReturnsNotEnteredFailure()
    {
        var (result, output) = Run("www.example.org\n\n");

        AssertFailure(result, ExternalLinkField.NotEnteredCode, "Veza nije dodata.");
        Assert.That(output, Does.Contain("Veza nije prihvaćena:"));
    }

    [Test]
    public void Read_InvalidAddressThenEndOfInput_ReturnsInputEndedFailure()
    {
        var (result, output) = Run("www.example.org\n");

        AssertFailure(result, ExternalLinkField.InputEndedCode, "Unos je prekinut. Veza nije dodata.");
        Assert.That(output, Does.Contain("Unos je prekinut."));
    }

    // Granično ponašanje

    [Test]
    public void Read_EmptyMaterial_ReturnsValidationFailureBeforeAsking()
    {
        var (result, output) = Run("https://example.org\n", Guid.Empty);

        AssertFailure(result, MaterialExternalLinkRules.ValidationCode, "Materijal mora biti zadat.");
        Assert.Multiple(() =>
        {
            Assert.That(output, Is.EqualTo("Veza nije dodata: Materijal mora biti zadat." + Environment.NewLine));
            Assert.That(output, Does.Not.Contain(ExternalLinkField.Prompt));
        });
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }
        return count;
    }
}

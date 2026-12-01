using Application.Materials;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class AttachmentUploadPolicyTests
{
    private const long TwentyMegabytes = 20L * 1024 * 1024;

    [Test]
    public void Constructor_StoresAgreedExtensionsAndMaxSize()
    {
        var extensions = new[] { ".pdf", ".docx", ".pptx", ".xlsx", ".txt", ".png", ".jpg", ".jpeg", ".zip" };

        var policy = new AttachmentUploadPolicy(extensions, TwentyMegabytes);

        Assert.Multiple(() =>
        {
            Assert.That(policy.AllowedExtensions, Is.EquivalentTo(extensions));
            Assert.That(policy.MaxSizeInBytes, Is.EqualTo(20_971_520));
        });
    }

    [Test]
    public void Constructor_NormalizesExtensionsToTrimmedLowerCase()
    {
        var policy = new AttachmentUploadPolicy(new[] { ".PDF", "  .Docx ", ".JpEg" }, TwentyMegabytes);

        Assert.That(policy.AllowedExtensions, Is.EquivalentTo(new[] { ".pdf", ".docx", ".jpeg" }));
    }

    [Test]
    public void Constructor_MergesDuplicateExtensions()
    {
        var policy = new AttachmentUploadPolicy(new[] { ".pdf", ".PDF", " .pdf " }, TwentyMegabytes);

        Assert.That(policy.AllowedExtensions, Is.EquivalentTo(new[] { ".pdf" }));
    }

    [Test]
    public void Constructor_AcceptsMinimalPositiveMaxSize()
    {
        var policy = new AttachmentUploadPolicy(new[] { ".pdf" }, 1);

        Assert.That(policy.MaxSizeInBytes, Is.EqualTo(1));
    }

    [Test]
    public void Constructor_DoesNotValidateAndSkipsBlankExtensions()
    {
        var policy = new AttachmentUploadPolicy(new[] { ".pdf", "   ", null }, 0);

        Assert.Multiple(() =>
        {
            Assert.That(policy.AllowedExtensions, Is.EquivalentTo(new[] { ".pdf" }));
            Assert.That(policy.MaxSizeInBytes, Is.EqualTo(0));
        });
    }

    // Provera konfiguracije: Create vraća MaterialResult umesto izuzetka (ADR-0005).

    private const string InvalidConfiguration = "konfiguracija.neispravna";

    [Test]
    public void Create_ValidConfiguration_ReturnsPolicyWithSameValues()
    {
        var extensions = new[] { ".pdf", ".docx", ".pptx", ".xlsx", ".txt", ".png", ".jpg", ".jpeg", ".zip" };

        var result = AttachmentUploadPolicy.Create(extensions, TwentyMegabytes);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Error.Code, Is.Empty);
            Assert.That(result.Value.AllowedExtensions, Is.EquivalentTo(extensions));
            Assert.That(result.Value.MaxSizeInBytes, Is.EqualTo(TwentyMegabytes));
        });
    }

    [Test]
    public void Create_NormalizesExtensions()
    {
        var result = AttachmentUploadPolicy.Create(new[] { ".PDF", "  .Docx ", ".pdf" }, TwentyMegabytes);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.AllowedExtensions, Is.EquivalentTo(new[] { ".pdf", ".docx" }));
        });
    }

    [Test]
    public void Create_MinimalPositiveMaxSize_Succeeds()
    {
        var result = AttachmentUploadPolicy.Create(new[] { ".pdf" }, 1);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.MaxSizeInBytes, Is.EqualTo(1));
        });
    }

    [Test]
    public void Create_NullExtensionList_Fails()
    {
        var result = AttachmentUploadPolicy.Create(null, TwentyMegabytes);

        AssertInvalidConfiguration(result, "Mora biti zadata bar jedna dozvoljena ekstenzija priloga.");
    }

    [Test]
    public void Create_EmptyExtensionList_Fails()
    {
        var result = AttachmentUploadPolicy.Create(Array.Empty<string>(), TwentyMegabytes);

        AssertInvalidConfiguration(result, "Mora biti zadata bar jedna dozvoljena ekstenzija priloga.");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Create_BlankExtension_Fails(string? extension)
    {
        var result = AttachmentUploadPolicy.Create(new[] { ".pdf", extension }, TwentyMegabytes);

        AssertInvalidConfiguration(result, "Dozvoljena ekstenzija ne sme biti prazna.");
    }

    [TestCase("pdf")]
    [TestCase(".")]
    [TestCase(".p df")]
    public void Create_MalformedExtension_Fails(string extension)
    {
        var result = AttachmentUploadPolicy.Create(new[] { extension }, TwentyMegabytes);

        AssertInvalidConfiguration(result, $"Ekstenzija '{extension}' nije ispravna; očekuje se oblik '.pdf'.");
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void Create_NonPositiveMaxSize_Fails(long maxSize)
    {
        var result = AttachmentUploadPolicy.Create(new[] { ".pdf" }, maxSize);

        AssertInvalidConfiguration(result, "Maksimalna veličina priloga mora biti veća od nule.");
    }

    [Test]
    public void Create_InvalidConfiguration_FallbackAllowsNoFile()
    {
        var result = AttachmentUploadPolicy.Create(Array.Empty<string>(), TwentyMegabytes);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Value.AllowedExtensions, Is.Empty);
            Assert.That(result.Value.IsAllowedFileName("skripta.pdf"), Is.False);
        });
    }

    private static void AssertInvalidConfiguration(
        MaterialResult<AttachmentUploadPolicy> result, string expectedMessage)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo(InvalidConfiguration));
            Assert.That(result.Error.Message, Is.EqualTo(expectedMessage));
        });
    }

    // US-05, tačka 2: provera konkretne datoteke.

    private static AttachmentUploadPolicy AgreedPolicy() => new(
        new[] { ".pdf", ".docx", ".pptx", ".xlsx", ".txt", ".png", ".jpg", ".jpeg", ".zip" },
        TwentyMegabytes);

    [TestCase("skripta.pdf")]
    [TestCase("SKRIPTA.PDF")]
    [TestCase("  predavanje 1.pptx  ")]
    [TestCase("tabela.v2.xlsx")]
    [TestCase("slika.JpEg")]
    public void IsAllowedFileName_AllowedExtension_ReturnsTrue(string fileName)
    {
        Assert.That(AgreedPolicy().IsAllowedFileName(fileName), Is.True);
    }

    [TestCase("program.exe")]
    [TestCase("skripta.pdf.exe")]
    [TestCase("arhiva.tar.gz")]
    [TestCase("makro.docm")]
    [TestCase("bez-ekstenzije")]
    [TestCase("tacka-na-kraju.")]
    [TestCase(".pdf.")]
    public void IsAllowedFileName_NotAllowedExtension_ReturnsFalse(string fileName)
    {
        Assert.That(AgreedPolicy().IsAllowedFileName(fileName), Is.False);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void IsAllowedFileName_BlankName_ReturnsFalse(string? fileName)
    {
        Assert.That(AgreedPolicy().IsAllowedFileName(fileName), Is.False);
    }

    [TestCase(0L)]
    [TestCase(1L)]
    [TestCase(TwentyMegabytes - 1)]
    [TestCase(TwentyMegabytes)]
    public void IsWithinMaxSize_UpToLimit_ReturnsTrue(long size)
    {
        Assert.That(AgreedPolicy().IsWithinMaxSize(size), Is.True);
    }

    [TestCase(TwentyMegabytes + 1)]
    [TestCase(long.MaxValue)]
    [TestCase(-1L)]
    public void IsWithinMaxSize_OverLimitOrNegative_ReturnsFalse(long size)
    {
        Assert.That(AgreedPolicy().IsWithinMaxSize(size), Is.False);
    }

    // US-05, tačka 3: prikaz pravila korisniku u poruci o grešci.

    [Test]
    public void AllowedExtensionsDisplay_AgreedPolicy_IsSortedAndCommaSeparated()
    {
        Assert.That(
            AgreedPolicy().AllowedExtensionsDisplay,
            Is.EqualTo(".docx, .jpeg, .jpg, .pdf, .png, .pptx, .txt, .xlsx, .zip"));
    }

    [Test]
    public void AllowedExtensionsDisplay_ShowsNormalizedExtensionsOnce()
    {
        var policy = new AttachmentUploadPolicy(new[] { " .ZIP", ".pdf", ".PDF" }, TwentyMegabytes);

        Assert.That(policy.AllowedExtensionsDisplay, Is.EqualTo(".pdf, .zip"));
    }

    [TestCase(TwentyMegabytes, "20 MB")]
    [TestCase(1024L * 1024, "1 MB")]
    [TestCase(1024L * 1024 * 3 / 2, "1.5 MB")]
    [TestCase(TwentyMegabytes - 1, "19.9 MB")]
    [TestCase(1024L * 1024 - 1, "1023.9 KB")]
    [TestCase(500L * 1024, "500 KB")]
    [TestCase(1024L, "1 KB")]
    [TestCase(1023L, "1023 B")]
    [TestCase(1L, "1 B")]
    public void MaxSizeDisplay_IsReadableAndNeverAboveRealLimit(long maxSize, string expected)
    {
        var policy = new AttachmentUploadPolicy(new[] { ".pdf" }, maxSize);

        Assert.That(policy.MaxSizeDisplay, Is.EqualTo(expected));
    }

    // Isti tekst poruke koriste provera na serveru i provera na klijentu.

    [Test]
    public void DescribeRejection_UnsupportedType_NamesFileAndListsAllowedTypes()
    {
        Assert.That(
            AgreedPolicy().DescribeRejection(AttachmentRejectionReason.UnsupportedType, " program.exe "),
            Is.EqualTo("Datoteka 'program.exe' nije priložena: tip datoteke nije dozvoljen. " +
                       "Dozvoljeni tipovi: .docx, .jpeg, .jpg, .pdf, .png, .pptx, .txt, .xlsx, .zip."));
    }

    [Test]
    public void DescribeRejection_TooLarge_NamesFileAndReadableLimit()
    {
        Assert.That(
            AgreedPolicy().DescribeRejection(AttachmentRejectionReason.TooLarge, "velika.pdf"),
            Is.EqualTo("Datoteka 'velika.pdf' nije priložena: veća je od dozvoljenih 20 MB."));
    }

    [Test]
    public void DescribeRejection_UnknownReason_ReturnsGeneralMessage()
    {
        Assert.That(
            AgreedPolicy().DescribeRejection((AttachmentRejectionReason)99, " a.pdf "),
            Is.EqualTo("Datoteka 'a.pdf' nije priložena."));
    }
}

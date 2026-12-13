using Domain.Materials;
using NUnit.Framework;

namespace Tests.Domain;

[TestFixture]
public sealed class MaterialAttachmentTests
{
    private static readonly Guid AttachmentId = Guid.NewGuid();
    private static readonly Guid MaterialId = Guid.NewGuid();
    private const string StorageKey = "0123456789abcdef0123456789abcdef";

    // Pozitivno ponašanje

    [Test]
    public void Constructor_ValidData_StoresOriginalNameTypeAndSize()
    {
        var attachment = new MaterialAttachment(
            AttachmentId, MaterialId, "Predavanje 1.pdf", "application/pdf", 2048, StorageKey);

        Assert.Multiple(() =>
        {
            Assert.That(attachment.Id, Is.EqualTo(AttachmentId));
            Assert.That(attachment.MaterialId, Is.EqualTo(MaterialId));
            Assert.That(attachment.OriginalFileName, Is.EqualTo("Predavanje 1.pdf"));
            Assert.That(attachment.ContentType, Is.EqualTo("application/pdf"));
            Assert.That(attachment.SizeInBytes, Is.EqualTo(2048));
            Assert.That(attachment.StorageKey, Is.EqualTo(StorageKey));
        });
    }

    [Test]
    public void Constructor_TrimsNameAndType()
    {
        var attachment = new MaterialAttachment(
            AttachmentId, MaterialId, "  vezbe.docx  ", " application/msword ", 10, StorageKey);

        Assert.That(attachment.OriginalFileName, Is.EqualTo("vezbe.docx"));
        Assert.That(attachment.ContentType, Is.EqualTo("application/msword"));
    }

    [Test]
    public void Constructor_KeepsUnicodeOriginalName()
    {
        var attachment = new MaterialAttachment(
            AttachmentId, MaterialId, "Uvod u čvorove – šema.pdf", "application/pdf", 1, StorageKey);

        Assert.That(attachment.OriginalFileName, Is.EqualTo("Uvod u čvorove – šema.pdf"));
    }

    // Granično ponašanje

    [Test]
    public void Constructor_ZeroSize_IsAllowed()
    {
        var attachment = new MaterialAttachment(
            AttachmentId, MaterialId, "prazno.txt", "text/plain", 0, StorageKey);

        Assert.That(attachment.SizeInBytes, Is.EqualTo(0));
    }

    [Test]
    public void Constructor_SizeLargerThanInt32_IsStoredExactly()
    {
        const long size = (long)int.MaxValue + 1;

        var attachment = new MaterialAttachment(
            AttachmentId, MaterialId, "video.mp4", "video/mp4", size, StorageKey);

        Assert.That(attachment.SizeInBytes, Is.EqualTo(size));
    }

    [Test]
    public void DefaultConstructor_HasEmptyNotNullValues()
    {
        var attachment = new MaterialAttachment();

        Assert.Multiple(() =>
        {
            Assert.That(attachment.Id, Is.EqualTo(Guid.Empty));
            Assert.That(attachment.MaterialId, Is.EqualTo(Guid.Empty));
            Assert.That(attachment.OriginalFileName, Is.Not.Null.And.Empty);
            Assert.That(attachment.ContentType, Is.Not.Null.And.Empty);
            Assert.That(attachment.SizeInBytes, Is.EqualTo(0));
            Assert.That(attachment.StorageKey, Is.Not.Null.And.Empty);
        });
    }
}

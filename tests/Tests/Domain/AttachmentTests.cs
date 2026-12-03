using NUnit.Framework;
using Domain.Submissions;

namespace Tests.Domain;

[TestFixture]
public class AttachmentTests
{
    [Test]
    public void Create_SetsValues()
    {
        var attachment = Attachment.Create(" rad.pdf ", "application/pdf", 2048).Value!;

        Assert.That(attachment.FileName, Is.EqualTo("rad.pdf"));
        Assert.That(attachment.FileType, Is.EqualTo("application/pdf"));
        Assert.That(attachment.Size, Is.EqualTo(2048));
    }

    [Test]
    public void Create_RejectsBlankFileName()
    {
        var result = Attachment.Create(" ", "application/pdf", 2048);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("MissingAttachmentName"));
        Assert.That(result.Value, Is.Null);
    }

    [Test]
    public void Create_RejectsBlankFileType()
    {
        var result = Attachment.Create("rad.pdf", "", 2048);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("MissingAttachmentType"));
        Assert.That(result.Value, Is.Null);
    }

    [Test]
    public void Create_RejectsZeroSize()
    {
        var result = Attachment.Create("rad.pdf", "application/pdf", 0);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("InvalidAttachmentSize"));
        Assert.That(result.Value, Is.Null);
    }
}

using NUnit.Framework;
using Domain.Submissions;

namespace Tests.Domain;

[TestFixture]
public class SubmissionTests
{
    [Test]
    public void Create_SetsValues()
    {
        var id = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var submittedAt = new DateTimeOffset(2026, 11, 7, 20, 0, 0, TimeSpan.Zero);
        var attachments = new List<Attachment>();
        attachments.Add(Attachment.Create("rad.pdf", "application/pdf", 2048).Value!);

        var submission = Submission.Create(id, assignmentId, studentId, " Moj rad ", attachments, submittedAt).Value!;

        Assert.That(submission.Id, Is.EqualTo(id));
        Assert.That(submission.AssignmentId, Is.EqualTo(assignmentId));
        Assert.That(submission.StudentId, Is.EqualTo(studentId));
        Assert.That(submission.Text, Is.EqualTo("Moj rad"));
        Assert.That(submission.Attachments.Count, Is.EqualTo(1));
        Assert.That(submission.SubmittedAt, Is.EqualTo(submittedAt));
    }

    [Test]
    public void Create_RejectsEmptyId()
    {
        var result = Submission.Create(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), "Moj rad", null, DateTimeOffset.UtcNow);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("InvalidSubmissionId"));
        Assert.That(result.Value, Is.Null);
    }

    [Test]
    public void Create_RejectsEmptyAssignmentId()
    {
        var result = Submission.Create(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), "Moj rad", null, DateTimeOffset.UtcNow);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("InvalidAssignmentId"));
        Assert.That(result.Value, Is.Null);
    }

    [Test]
    public void Create_RejectsEmptyStudentId()
    {
        var result = Submission.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, "Moj rad", null, DateTimeOffset.UtcNow);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("InvalidStudentId"));
        Assert.That(result.Value, Is.Null);
    }

    [Test]
    public void Create_OnlyText_IsAccepted()
    {
        var submission = Submission.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Moj rad", null, DateTimeOffset.UtcNow).Value!;

        Assert.That(submission.Text, Is.EqualTo("Moj rad"));
        Assert.That(submission.Attachments.Count, Is.EqualTo(0));
    }

    [Test]
    public void Create_OnlyAttachment_IsAccepted()
    {
        var attachments = new List<Attachment>();
        attachments.Add(Attachment.Create("rad.pdf", "application/pdf", 2048).Value!);

        var submission = Submission.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, attachments, DateTimeOffset.UtcNow).Value!;

        Assert.That(submission.Text, Is.EqualTo(""));
        Assert.That(submission.Attachments.Count, Is.EqualTo(1));
    }

    [Test]
    public void Create_WhitespaceTextWithAttachment_IsAccepted()
    {
        var attachments = new List<Attachment>();
        attachments.Add(Attachment.Create("rad.pdf", "application/pdf", 2048).Value!);

        var submission = Submission.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "   ", attachments, DateTimeOffset.UtcNow).Value!;

        Assert.That(submission.Text, Is.EqualTo(""));
        Assert.That(submission.Attachments.Count, Is.EqualTo(1));
    }

    [Test]
    public void Create_KeepsAttachmentsWhenSourceListChanges()
    {
        var attachment = Attachment.Create("rad.pdf", "application/pdf", 2048).Value!;
        var attachments = new List<Attachment> { attachment };
        var result = Submission.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            null, attachments, DateTimeOffset.UtcNow);

        attachments.Clear();

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value!.Attachments, Is.EqualTo(new[] { attachment }));
    }

    [Test]
    public void Create_RejectsNullAttachment()
    {
        var result = Submission.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            null, new Attachment[] { null! }, DateTimeOffset.UtcNow);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("InvalidAttachment"));
        Assert.That(result.Value, Is.Null);
    }

    [Test]
    public void Create_RejectsNoTextAndNoAttachments()
    {
        var result = Submission.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, null, DateTimeOffset.UtcNow);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("EmptySubmission"));
        Assert.That(result.Value, Is.Null);
    }

    [Test]
    public void Create_RejectsOnlyWhitespaceText()
    {
        var result = Submission.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "   ", null, DateTimeOffset.UtcNow);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("EmptySubmission"));
        Assert.That(result.Value, Is.Null);
    }
}

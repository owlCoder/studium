using Application.Submissions;
using Domain.Submissions;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public class GetOwnSubmissionHandlerTests
{
    private readonly Guid _studentId = Guid.NewGuid();
    private readonly Guid _assignmentId = Guid.NewGuid();

    [Test]
    public async Task HandleAsync_ReturnsOwnCurrentSubmissionWithItsDetails()
    {
        var submission = CreateSubmission(_assignmentId, _studentId);
        var repository = new Mock<ISubmissionRepository>(MockBehavior.Strict);
        repository.Setup(x => x.FindCurrentAsync(_assignmentId, _studentId)).ReturnsAsync(submission);
        var handler = CreateHandler(repository);

        var result = await handler.HandleAsync(_assignmentId);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.SameAs(submission));
        repository.Verify(x => x.FindCurrentAsync(_assignmentId, _studentId), Times.Once);
    }

    [Test]
    public async Task HandleAsync_ReturnsNotFoundWhenStudentHasNoSubmission()
    {
        var repository = new Mock<ISubmissionRepository>(MockBehavior.Strict);
        repository.Setup(x => x.FindCurrentAsync(_assignmentId, _studentId)).ReturnsAsync((Submission?)null);

        var result = await CreateHandler(repository).HandleAsync(_assignmentId);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("SubmissionNotFound"));
        Assert.That(result.Value, Is.Null);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task HandleAsync_DoesNotExposeSubmissionOutsideRequestedScope(bool otherStudent)
    {
        var submission = otherStudent
            ? CreateSubmission(_assignmentId, Guid.NewGuid())
            : CreateSubmission(Guid.NewGuid(), _studentId);
        var repository = new Mock<ISubmissionRepository>(MockBehavior.Strict);
        repository.Setup(x => x.FindCurrentAsync(_assignmentId, _studentId)).ReturnsAsync(submission);

        var result = await CreateHandler(repository).HandleAsync(_assignmentId);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("SubmissionNotFound"));
        Assert.That(result.Value, Is.Null);
    }

    [Test]
    public async Task HandleAsync_ReadsCurrentSubmissionOnEveryRequest()
    {
        var previous = CreateSubmission(_assignmentId, _studentId);
        var current = CreateSubmission(_assignmentId, _studentId);
        var repository = new Mock<ISubmissionRepository>(MockBehavior.Strict);
        repository.SetupSequence(x => x.FindCurrentAsync(_assignmentId, _studentId))
            .ReturnsAsync(previous)
            .ReturnsAsync(current);
        var handler = CreateHandler(repository);

        Assert.That((await handler.HandleAsync(_assignmentId)).Value, Is.SameAs(previous));
        Assert.That((await handler.HandleAsync(_assignmentId)).Value, Is.SameAs(current));
    }

    [Test]
    public async Task HandleAsync_RejectsMissingStudentIdentity()
    {
        var repository = new Mock<ISubmissionRepository>(MockBehavior.Strict);
        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(x => x.GetStudentIdAsync()).ReturnsAsync(Guid.Empty);
        var handler = new GetOwnSubmissionHandler(currentUser.Object, repository.Object);

        var result = await handler.HandleAsync(_assignmentId);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("StudentIdentityRequired"));
        repository.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_RejectsEmptyAssignmentId()
    {
        var repository = new Mock<ISubmissionRepository>(MockBehavior.Strict);

        var result = await CreateHandler(repository).HandleAsync(Guid.Empty);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("InvalidAssignmentId"));
        repository.VerifyNoOtherCalls();
    }

    private GetOwnSubmissionHandler CreateHandler(Mock<ISubmissionRepository> repository)
    {
        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(x => x.GetStudentIdAsync()).ReturnsAsync(_studentId);
        return new GetOwnSubmissionHandler(currentUser.Object, repository.Object);
    }

    private static Submission CreateSubmission(Guid assignmentId, Guid studentId)
    {
        return Submission.Create(Guid.NewGuid(), assignmentId, studentId, "Moj rad",
            new List<Attachment> { Attachment.Create("rad.pdf", "application/pdf", 1024).Value! },
            new DateTimeOffset(2026, 11, 23, 12, 0, 0, TimeSpan.Zero)).Value!;
    }
}

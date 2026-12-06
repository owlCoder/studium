using Moq;
using NUnit.Framework;
using Application.Submissions;
using Domain.Submissions;
using Domain.Results;
using Infrastructure.Submissions;

namespace Tests.Application;

[TestFixture]
public class ReplaceSubmissionHandlerTests
{
    [Test]
    public async Task HandleAsync_ReplacesOwnSubmissionWithNewVersion()
    {
        var studentId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var deadline = new DateTimeOffset(2026, 12, 20, 23, 59, 0, TimeSpan.Zero);
        var current = CreateSubmission(assignmentId, studentId, "Prva verzija");

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(x => x.GetStudentIdAsync()).ReturnsAsync(studentId);

        var clock = new Mock<IClock>();
        clock.Setup(x => x.UtcNow).Returns(now);

        var assignmentReader = new Mock<IAssignmentReader>();
        assignmentReader.Setup(x => x.GetByIdAsync(assignmentId))
            .ReturnsAsync(new AssignmentInfo(Guid.NewGuid(), AssignmentState.Published, deadline));

        var repository = new Mock<ISubmissionRepository>();
        repository.Setup(x => x.FindCurrentAsync(assignmentId, studentId)).ReturnsAsync(current);
        repository.Setup(x => x.ReplaceAsync(It.IsAny<Submission>(), It.IsAny<Submission>()))
            .ReturnsAsync(Result.Success());

        var handler = new ReplaceSubmissionHandler(currentUser.Object, clock.Object, assignmentReader.Object, repository.Object);
        var command = new SubmitWorkCommand(assignmentId, "Nova verzija", null);

        var result = await handler.HandleAsync(command);
        var confirmation = result.Confirmation!;

        Assert.That(result.Success, Is.True);
        Assert.That(confirmation.SubmissionId, Is.Not.EqualTo(current.Id));
        Assert.That(confirmation.SubmittedAt, Is.EqualTo(now));

        // Stara predaja se menja novom verzijom istog studenta za isti zadatak.
        repository.Verify(x => x.ReplaceAsync(
            current,
            It.Is<Submission>(s =>
                s.Id == confirmation.SubmissionId &&
                s.StudentId == studentId &&
                s.AssignmentId == assignmentId &&
                s.Text == "Nova verzija")),
            Times.Once);
    }

    [Test]
    public async Task HandleAsync_AfterReplace_NewSubmissionIsShownAsCurrent()
    {
        var studentId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();
        var deadline = new DateTimeOffset(2026, 12, 20, 23, 59, 0, TimeSpan.Zero);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(x => x.GetStudentIdAsync()).ReturnsAsync(studentId);

        var clock = new Mock<IClock>();
        clock.Setup(x => x.UtcNow).Returns(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));

        var assignmentReader = new Mock<IAssignmentReader>();
        assignmentReader.Setup(x => x.GetByIdAsync(assignmentId))
            .ReturnsAsync(new AssignmentInfo(Guid.NewGuid(), AssignmentState.Published, deadline));

        // Pravi memorijski repozitorijum, isti onaj koji koristi pregled sopstvene predaje.
        var repository = new InMemorySubmissionRepository();
        await repository.AddAsync(CreateSubmission(assignmentId, studentId, "Prva verzija"));

        var handler = new ReplaceSubmissionHandler(currentUser.Object, clock.Object, assignmentReader.Object, repository);
        var result = await handler.HandleAsync(new SubmitWorkCommand(assignmentId, "Nova verzija", null));

        // Pregled sopstvene predaje sada prikazuje novu verziju.
        var view = new GetOwnSubmissionHandler(currentUser.Object, repository);
        var shown = await view.HandleAsync(assignmentId);

        Assert.That(result.Success, Is.True);
        Assert.That(shown.IsSuccess, Is.True);
        Assert.That(shown.Value!.Text, Is.EqualTo("Nova verzija"));
        Assert.That(shown.Value.Id, Is.EqualTo(result.Confirmation!.SubmissionId));
    }

    [Test]
    public async Task HandleAsync_StudentHasNoSubmission_IsRejected()
    {
        var assignmentId = Guid.NewGuid();
        var deadline = new DateTimeOffset(2026, 12, 20, 23, 59, 0, TimeSpan.Zero);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(x => x.GetStudentIdAsync()).ReturnsAsync(Guid.NewGuid());

        var clock = new Mock<IClock>();
        clock.Setup(x => x.UtcNow).Returns(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));

        var assignmentReader = new Mock<IAssignmentReader>();
        assignmentReader.Setup(x => x.GetByIdAsync(assignmentId))
            .ReturnsAsync(new AssignmentInfo(Guid.NewGuid(), AssignmentState.Published, deadline));

        // Student još nije predao rad, pa nema šta da zameni.
        var repository = new Mock<ISubmissionRepository>();
        repository.Setup(x => x.FindCurrentAsync(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .ReturnsAsync((Submission?)null);

        var handler = new ReplaceSubmissionHandler(currentUser.Object, clock.Object, assignmentReader.Object, repository.Object);
        var result = await handler.HandleAsync(new SubmitWorkCommand(assignmentId, "Nova verzija", null));

        Assert.That(result.Success, Is.False);
        Assert.That(result.ErrorCode, Is.EqualTo("SubmissionNotFound"));
        Assert.That(result.Confirmation, Is.Null);
        repository.Verify(x => x.ReplaceAsync(It.IsAny<Submission>(), It.IsAny<Submission>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_CannotReplaceAnotherStudentsSubmission()
    {
        var studentId = Guid.NewGuid();
        var otherStudentId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();
        var deadline = new DateTimeOffset(2026, 12, 20, 23, 59, 0, TimeSpan.Zero);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(x => x.GetStudentIdAsync()).ReturnsAsync(studentId);

        var clock = new Mock<IClock>();
        clock.Setup(x => x.UtcNow).Returns(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));

        var assignmentReader = new Mock<IAssignmentReader>();
        assignmentReader.Setup(x => x.GetByIdAsync(assignmentId))
            .ReturnsAsync(new AssignmentInfo(Guid.NewGuid(), AssignmentState.Published, deadline));

        // Na istom zadatku postoji samo predaja drugog studenta.
        var repository = new InMemorySubmissionRepository();
        var otherSubmission = CreateSubmission(assignmentId, otherStudentId, "Tuđi rad");
        await repository.AddAsync(otherSubmission);

        var handler = new ReplaceSubmissionHandler(currentUser.Object, clock.Object, assignmentReader.Object, repository);
        var result = await handler.HandleAsync(new SubmitWorkCommand(assignmentId, "Moja verzija", null));

        // Zamena je odbijena, a tuđa predaja je ostala ista.
        Assert.That(result.Success, Is.False);
        Assert.That(result.ErrorCode, Is.EqualTo("SubmissionNotFound"));
        Assert.That(await repository.FindCurrentAsync(assignmentId, otherStudentId), Is.SameAs(otherSubmission));
    }

    [Test]
    public async Task HandleAsync_NoStudentIdentity_IsRejected()
    {
        // Nema prijavljenog studenta (npr. prijavljen je nastavnik).
        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(x => x.GetStudentIdAsync()).ReturnsAsync(Guid.Empty);

        var clock = new Mock<IClock>();
        clock.Setup(x => x.UtcNow).Returns(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));

        var assignmentReader = new Mock<IAssignmentReader>();
        var repository = new Mock<ISubmissionRepository>();

        var handler = new ReplaceSubmissionHandler(currentUser.Object, clock.Object, assignmentReader.Object, repository.Object);
        var result = await handler.HandleAsync(new SubmitWorkCommand(Guid.NewGuid(), "Nova verzija", null));

        Assert.That(result.Success, Is.False);
        Assert.That(result.ErrorCode, Is.EqualTo("StudentIdentityRequired"));
        repository.Verify(x => x.ReplaceAsync(It.IsAny<Submission>(), It.IsAny<Submission>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_AssignmentDoesNotExist_IsRejected()
    {
        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(x => x.GetStudentIdAsync()).ReturnsAsync(Guid.NewGuid());

        var clock = new Mock<IClock>();
        clock.Setup(x => x.UtcNow).Returns(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));

        // Čitač ne nalazi zadatak i vraća null.
        var assignmentReader = new Mock<IAssignmentReader>();
        assignmentReader.Setup(x => x.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((AssignmentInfo?)null);

        var repository = new Mock<ISubmissionRepository>();

        var handler = new ReplaceSubmissionHandler(currentUser.Object, clock.Object, assignmentReader.Object, repository.Object);
        var result = await handler.HandleAsync(new SubmitWorkCommand(Guid.NewGuid(), "Nova verzija", null));

        Assert.That(result.Success, Is.False);
        Assert.That(result.ErrorCode, Is.EqualTo("AssignmentNotFound"));
        repository.Verify(x => x.ReplaceAsync(It.IsAny<Submission>(), It.IsAny<Submission>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_ReplacedExactlyAtDeadline_IsAccepted()
    {
        var studentId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();
        var deadline = new DateTimeOffset(2026, 12, 20, 23, 59, 0, TimeSpan.Zero);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(x => x.GetStudentIdAsync()).ReturnsAsync(studentId);

        // Student menja rad tačno u trenutku roka.
        var clock = new Mock<IClock>();
        clock.Setup(x => x.UtcNow).Returns(deadline);

        var assignmentReader = new Mock<IAssignmentReader>();
        assignmentReader.Setup(x => x.GetByIdAsync(assignmentId))
            .ReturnsAsync(new AssignmentInfo(Guid.NewGuid(), AssignmentState.Published, deadline));

        var repository = new Mock<ISubmissionRepository>();
        repository.Setup(x => x.FindCurrentAsync(assignmentId, studentId))
            .ReturnsAsync(CreateSubmission(assignmentId, studentId, "Prva verzija"));
        repository.Setup(x => x.ReplaceAsync(It.IsAny<Submission>(), It.IsAny<Submission>()))
            .ReturnsAsync(Result.Success());

        var handler = new ReplaceSubmissionHandler(currentUser.Object, clock.Object, assignmentReader.Object, repository.Object);
        var result = await handler.HandleAsync(new SubmitWorkCommand(assignmentId, "Nova verzija", null));

        // Rok je uključiv, pa zamena prolazi.
        Assert.That(result.Success, Is.True);
        Assert.That(result.Confirmation!.SubmittedAt, Is.EqualTo(deadline));
        repository.Verify(x => x.ReplaceAsync(It.IsAny<Submission>(), It.IsAny<Submission>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_ReplacedAfterDeadline_IsRejected()
    {
        var studentId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();
        var deadline = new DateTimeOffset(2026, 12, 20, 23, 59, 0, TimeSpan.Zero);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(x => x.GetStudentIdAsync()).ReturnsAsync(studentId);

        // Student pokušava zamenu jedan tick posle roka.
        var clock = new Mock<IClock>();
        clock.Setup(x => x.UtcNow).Returns(deadline.AddTicks(1));

        var assignmentReader = new Mock<IAssignmentReader>();
        assignmentReader.Setup(x => x.GetByIdAsync(assignmentId))
            .ReturnsAsync(new AssignmentInfo(Guid.NewGuid(), AssignmentState.Published, deadline));

        var repository = new Mock<ISubmissionRepository>();
        repository.Setup(x => x.FindCurrentAsync(assignmentId, studentId))
            .ReturnsAsync(CreateSubmission(assignmentId, studentId, "Prva verzija"));

        var handler = new ReplaceSubmissionHandler(currentUser.Object, clock.Object, assignmentReader.Object, repository.Object);
        var result = await handler.HandleAsync(new SubmitWorkCommand(assignmentId, "Nova verzija", null));

        Assert.That(result.Success, Is.False);
        Assert.That(result.ErrorCode, Is.EqualTo("DeadlinePassed"));
        Assert.That(result.Confirmation, Is.Null);
        repository.Verify(x => x.ReplaceAsync(It.IsAny<Submission>(), It.IsAny<Submission>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_AssignmentClosed_IsRejected()
    {
        var studentId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();
        var deadline = new DateTimeOffset(2026, 12, 20, 23, 59, 0, TimeSpan.Zero);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(x => x.GetStudentIdAsync()).ReturnsAsync(studentId);

        // Rok još nije istekao, ali je zadatak zatvoren.
        var clock = new Mock<IClock>();
        clock.Setup(x => x.UtcNow).Returns(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));

        var assignmentReader = new Mock<IAssignmentReader>();
        assignmentReader.Setup(x => x.GetByIdAsync(assignmentId))
            .ReturnsAsync(new AssignmentInfo(Guid.NewGuid(), AssignmentState.Closed, deadline));

        var repository = new Mock<ISubmissionRepository>();
        repository.Setup(x => x.FindCurrentAsync(assignmentId, studentId))
            .ReturnsAsync(CreateSubmission(assignmentId, studentId, "Prva verzija"));

        var handler = new ReplaceSubmissionHandler(currentUser.Object, clock.Object, assignmentReader.Object, repository.Object);
        var result = await handler.HandleAsync(new SubmitWorkCommand(assignmentId, "Nova verzija", null));

        Assert.That(result.Success, Is.False);
        Assert.That(result.ErrorCode, Is.EqualTo("AssignmentClosed"));
        Assert.That(result.Confirmation, Is.Null);
        repository.Verify(x => x.ReplaceAsync(It.IsAny<Submission>(), It.IsAny<Submission>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_EmptyNewVersion_KeepsPreviousSubmission()
    {
        var studentId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();
        var deadline = new DateTimeOffset(2026, 12, 20, 23, 59, 0, TimeSpan.Zero);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(x => x.GetStudentIdAsync()).ReturnsAsync(studentId);

        var clock = new Mock<IClock>();
        clock.Setup(x => x.UtcNow).Returns(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));

        var assignmentReader = new Mock<IAssignmentReader>();
        assignmentReader.Setup(x => x.GetByIdAsync(assignmentId))
            .ReturnsAsync(new AssignmentInfo(Guid.NewGuid(), AssignmentState.Published, deadline));

        var repository = new InMemorySubmissionRepository();
        var previous = CreateSubmission(assignmentId, studentId, "Prva verzija");
        await repository.AddAsync(previous);

        // Nova verzija nema ni tekst ni priloge, pa zamena ne uspeva.
        var handler = new ReplaceSubmissionHandler(currentUser.Object, clock.Object, assignmentReader.Object, repository);
        var result = await handler.HandleAsync(new SubmitWorkCommand(assignmentId, "   ", null));

        Assert.That(result.Success, Is.False);
        Assert.That(result.ErrorCode, Is.EqualTo("EmptySubmission"));

        // Prethodna predaja je i dalje važeća i dostupna studentu.
        var view = new GetOwnSubmissionHandler(currentUser.Object, repository);
        var shown = await view.HandleAsync(assignmentId);
        Assert.That(shown.IsSuccess, Is.True);
        Assert.That(shown.Value, Is.SameAs(previous));
    }

    [Test]
    public async Task HandleAsync_RepositoryFails_PreviousSubmissionStaysCurrent()
    {
        var studentId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();
        var deadline = new DateTimeOffset(2026, 12, 20, 23, 59, 0, TimeSpan.Zero);
        var previous = CreateSubmission(assignmentId, studentId, "Prva verzija");

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(x => x.GetStudentIdAsync()).ReturnsAsync(studentId);

        var clock = new Mock<IClock>();
        clock.Setup(x => x.UtcNow).Returns(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));

        var assignmentReader = new Mock<IAssignmentReader>();
        assignmentReader.Setup(x => x.GetByIdAsync(assignmentId))
            .ReturnsAsync(new AssignmentInfo(Guid.NewGuid(), AssignmentState.Published, deadline));

        // Repozitorijum odbija zamenu (npr. predaja je u međuvremenu promenjena).
        var repository = new Mock<ISubmissionRepository>();
        repository.Setup(x => x.FindCurrentAsync(assignmentId, studentId)).ReturnsAsync(previous);
        repository.Setup(x => x.ReplaceAsync(It.IsAny<Submission>(), It.IsAny<Submission>()))
            .ReturnsAsync(Result.Failure(new("SubmissionNotCurrent", "Predaja koja se menja više nije važeća.")));

        var handler = new ReplaceSubmissionHandler(currentUser.Object, clock.Object, assignmentReader.Object, repository.Object);
        var result = await handler.HandleAsync(new SubmitWorkCommand(assignmentId, "Nova verzija", null));

        // Student ne dobija potvrdu, jer nova verzija nije postala važeća.
        Assert.That(result.Success, Is.False);
        Assert.That(result.ErrorCode, Is.EqualTo("SubmissionNotCurrent"));
        Assert.That(result.Confirmation, Is.Null);
    }

    [Test]
    public async Task HandleAsync_RejectedAfterDeadline_PreviousSubmissionStaysAvailable()
    {
        var studentId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();
        var deadline = new DateTimeOffset(2026, 12, 20, 23, 59, 0, TimeSpan.Zero);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(x => x.GetStudentIdAsync()).ReturnsAsync(studentId);

        var clock = new Mock<IClock>();
        clock.Setup(x => x.UtcNow).Returns(deadline.AddMinutes(1));

        var assignmentReader = new Mock<IAssignmentReader>();
        assignmentReader.Setup(x => x.GetByIdAsync(assignmentId))
            .ReturnsAsync(new AssignmentInfo(Guid.NewGuid(), AssignmentState.Published, deadline));

        var repository = new InMemorySubmissionRepository();
        var previous = CreateSubmission(assignmentId, studentId, "Prva verzija");
        await repository.AddAsync(previous);

        var handler = new ReplaceSubmissionHandler(currentUser.Object, clock.Object, assignmentReader.Object, repository);
        var result = await handler.HandleAsync(new SubmitWorkCommand(assignmentId, "Nova verzija", null));

        // Zamena je odbijena, a stara predaja je i dalje jedina važeća.
        Assert.That(result.Success, Is.False);
        Assert.That(await repository.FindCurrentAsync(assignmentId, studentId), Is.SameAs(previous));
    }

    // Pomoćna metoda: pravi ispravnu predaju sa tekstom.
    private static Submission CreateSubmission(Guid assignmentId, Guid studentId, string text)
    {
        return Submission.Create(Guid.NewGuid(), assignmentId, studentId, text, null,
            new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero)).Value!;
    }
}

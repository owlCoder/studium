using Application.Access;
using Application.Assignments;
using Application.Interfaces;
using Application.Submissions;
using Domain.Assignments;
using Domain.Submissions;
using Infrastructure.Assignments;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Assignments;

[TestFixture]
public sealed class ReopenAssignmentHandlerTests
{
    private static readonly TimeSpan BelgradeOffset = TimeSpan.FromHours(1);

    private static readonly DateTimeOffset OriginalDeadline =
        new(2026, 11, 10, 23, 59, 0, BelgradeOffset);

    private static readonly DateTimeOffset Now =
        new(2026, 11, 12, 10, 0, 0, BelgradeOffset);

    private static readonly DateTimeOffset FutureDeadline =
        new(2026, 11, 15, 23, 59, 0, BelgradeOffset);

    [Test]
    public async Task HandleAsync_ReopensAndSavesClosedAssignmentWithFutureDeadline()
    {
        var assignment = CreateClosedAssignment();
        var repository = new FakeAssignmentRepository(assignment.Id, assignment);
        var access = AllowReopenOn(assignment.CourseOfferingId);
        var clock = FixedClock(Now);
        var handler = new ReopenAssignmentHandler(repository, access.Object, clock.Object);

        var result = await handler.HandleAsync(new ReopenAssignmentCommand(assignment.Id, FutureDeadline));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Error, Is.Null);
            Assert.That(result.ErrorKind, Is.Null);
            Assert.That(assignment.Status, Is.EqualTo(AssignmentStatus.Published));
            Assert.That(assignment.Deadline, Is.EqualTo(FutureDeadline));
            Assert.That(repository.SavedAssignment, Is.SameAs(assignment));
            Assert.That(repository.SaveCallCount, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task HandleAsync_RejectsPastDeadlineWithoutSavingOrMutatingAssignment()
    {
        var assignment = CreateClosedAssignment();
        var pastDeadline = new DateTimeOffset(2026, 11, 11, 23, 59, 0, BelgradeOffset);
        var repository = new FakeAssignmentRepository(assignment.Id, assignment);
        var handler = new ReopenAssignmentHandler(
            repository,
            AllowReopenOn(assignment.CourseOfferingId).Object,
            FixedClock(Now).Object);

        var result = await handler.HandleAsync(new ReopenAssignmentCommand(assignment.Id, pastDeadline));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.ErrorKind, Is.EqualTo(ReopenAssignmentErrorKind.InvalidDeadline));
            Assert.That(result.Error, Is.EqualTo("Novi rok za predaju mora biti u budućnosti."));
            Assert.That(assignment.Status, Is.EqualTo(AssignmentStatus.Closed));
            Assert.That(assignment.Deadline, Is.EqualTo(OriginalDeadline));
            Assert.That(repository.SaveCallCount, Is.Zero);
        });
    }

    [Test]
    public async Task HandleAsync_RejectsDeadlineEqualToCurrentTimeWithoutSaving()
    {
        var assignment = CreateClosedAssignment();
        var repository = new FakeAssignmentRepository(assignment.Id, assignment);
        var handler = new ReopenAssignmentHandler(
            repository,
            AllowReopenOn(assignment.CourseOfferingId).Object,
            FixedClock(Now).Object);

        var result = await handler.HandleAsync(new ReopenAssignmentCommand(assignment.Id, Now));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.ErrorKind, Is.EqualTo(ReopenAssignmentErrorKind.InvalidDeadline));
            Assert.That(result.Error, Is.EqualTo("Novi rok za predaju mora biti u budućnosti."));
            Assert.That(assignment.Status, Is.EqualTo(AssignmentStatus.Closed));
            Assert.That(assignment.Deadline, Is.EqualTo(OriginalDeadline));
            Assert.That(repository.SaveCallCount, Is.Zero);
        });
    }

    [Test]
    public async Task HandleAsync_RejectsAlreadyPublishedAssignmentAsInvalidState()
    {
        var assignment = Assignment.CreateDraft(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Domaći 1",
            "Opis zadatka",
            "Uputstvo za izradu",
            OriginalDeadline);
        Assert.That(assignment.Publish(), Is.Null);

        var repository = new FakeAssignmentRepository(assignment.Id, assignment);
        var handler = new ReopenAssignmentHandler(
            repository,
            AllowReopenOn(assignment.CourseOfferingId).Object,
            FixedClock(Now).Object);

        var result = await handler.HandleAsync(new ReopenAssignmentCommand(assignment.Id, FutureDeadline));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.ErrorKind, Is.EqualTo(ReopenAssignmentErrorKind.InvalidState));
            Assert.That(result.Error, Is.EqualTo("Ponovno otvaranje prijema dozvoljeno je samo za zatvoren zadatak."));
            Assert.That(assignment.Status, Is.EqualTo(AssignmentStatus.Published));
            Assert.That(assignment.Deadline, Is.EqualTo(OriginalDeadline));
            Assert.That(repository.SaveCallCount, Is.Zero);
        });
    }

    [Test]
    public async Task HandleAsync_RejectsDraftAssignmentAsInvalidState()
    {
        var assignment = Assignment.CreateDraft(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Domaći 1",
            "Opis zadatka",
            "Uputstvo za izradu",
            OriginalDeadline);

        var repository = new FakeAssignmentRepository(assignment.Id, assignment);
        var handler = new ReopenAssignmentHandler(
            repository,
            AllowReopenOn(assignment.CourseOfferingId).Object,
            FixedClock(Now).Object);

        var result = await handler.HandleAsync(new ReopenAssignmentCommand(assignment.Id, FutureDeadline));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.ErrorKind, Is.EqualTo(ReopenAssignmentErrorKind.InvalidState));
            Assert.That(assignment.Status, Is.EqualTo(AssignmentStatus.Draft));
            Assert.That(assignment.Deadline, Is.EqualTo(OriginalDeadline));
            Assert.That(repository.SaveCallCount, Is.Zero);
        });
    }

    [Test]
    public async Task HandleAsync_ReturnsNotFoundWhenAssignmentDoesNotExist()
    {
        var repository = new FakeAssignmentRepository();
        var access = new Mock<IAssignmentReopenAccess>(MockBehavior.Strict);
        var clock = new Mock<IClock>(MockBehavior.Strict);
        var handler = new ReopenAssignmentHandler(repository, access.Object, clock.Object);

        var result = await handler.HandleAsync(new ReopenAssignmentCommand(Guid.NewGuid(), FutureDeadline));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.ErrorKind, Is.EqualTo(ReopenAssignmentErrorKind.NotFound));
            Assert.That(result.Error, Is.EqualTo("Zadatak ne postoji."));
            Assert.That(repository.SaveCallCount, Is.Zero);
        });
    }

    [Test]
    public async Task HandleAsync_RejectsTeacherNotAssignedToCourseOffering()
    {
        var assignment = CreateClosedAssignment();
        var repository = new FakeAssignmentRepository(assignment.Id, assignment);
        var access = AllowReopenOn(Guid.NewGuid());
        var clock = new Mock<IClock>(MockBehavior.Strict);
        var handler = new ReopenAssignmentHandler(repository, access.Object, clock.Object);

        var result = await handler.HandleAsync(new ReopenAssignmentCommand(assignment.Id, FutureDeadline));

        access.Verify(x => x.CanReopenAsync(assignment.CourseOfferingId, CancellationToken.None), Times.Once);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.ErrorKind, Is.EqualTo(ReopenAssignmentErrorKind.Forbidden));
            Assert.That(assignment.Status, Is.EqualTo(AssignmentStatus.Closed));
            Assert.That(assignment.Deadline, Is.EqualTo(OriginalDeadline));
            Assert.That(repository.SaveCallCount, Is.Zero);
        });
    }

    [TestCase(UserRole.Teacher, true)]
    [TestCase(UserRole.Assistant, true)]
    [TestCase(UserRole.Student, false)]
    [TestCase(UserRole.Administrator, false)]
    public async Task AssignmentReopenAccess_AllowsOnlyStaffAssignedToOffering(UserRole role, bool expectedAllowed)
    {
        var userId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        var offeringAccess = new Mock<IOfferingAccessReader>();
        offeringAccess
            .Setup(x => x.IsTeacherOfOfferingAsync(userId, offeringId))
            .ReturnsAsync(true);

        var access = new AssignmentReopenAccess(new UserContext(userId, role), offeringAccess.Object);

        var allowed = await access.CanReopenAsync(offeringId);

        Assert.That(allowed, Is.EqualTo(expectedAllowed));
    }

    [Test]
    public async Task AssignmentReopenAccess_RejectsUnauthenticatedUserAndStaffFromOtherOffering()
    {
        var offeringId = Guid.NewGuid();
        var otherOfferingId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();

        var offeringAccess = new Mock<IOfferingAccessReader>();
        offeringAccess
            .Setup(x => x.IsTeacherOfOfferingAsync(teacherId, offeringId))
            .ReturnsAsync(true);
        offeringAccess
            .Setup(x => x.IsTeacherOfOfferingAsync(teacherId, otherOfferingId))
            .ReturnsAsync(false);

        var unauthenticated = new AssignmentReopenAccess(null, offeringAccess.Object);
        var otherOfferingTeacher = new AssignmentReopenAccess(
            new UserContext(teacherId, UserRole.Teacher),
            offeringAccess.Object);

        var unauthenticatedAllowed = await unauthenticated.CanReopenAsync(offeringId);
        var otherOfferingAllowed = await otherOfferingTeacher.CanReopenAsync(otherOfferingId);

        Assert.Multiple(() =>
        {
            Assert.That(unauthenticatedAllowed, Is.False);
            Assert.That(otherOfferingAllowed, Is.False);
        });
    }

    [Test]
    public async Task ReopenFlow_PreservesPriorSubmissionsAndAcceptsNewSubmissionsUntilNewDeadline()
    {
        var offeringId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();
        var studentA = Guid.NewGuid();
        var studentB = Guid.NewGuid();
        var studentC = Guid.NewGuid();

        var assignmentStore = new InMemoryAssignmentDraftWriter();
        var closedAssignment = Assignment.CreateClosed(
            assignmentId,
            offeringId,
            "Domaći 1",
            "Opis zadatka",
            "Uputstvo za izradu",
            OriginalDeadline);
        await assignmentStore.SaveAsync(closedAssignment);

        var submissions = new InMemorySubmissionStore();
        var priorSubmission = new Submission(
            Guid.NewGuid(),
            assignmentId,
            studentA,
            "Rad predat pre zatvaranja",
            null,
            new DateTimeOffset(2026, 11, 8, 18, 0, 0, BelgradeOffset));
        await submissions.AddAsync(priorSubmission);

        var assignmentReader = new AssignmentRepositoryReaderAdapter(assignmentStore);
        var clock = new MutableClock(Now);
        var currentUser = new MutableCurrentUser(studentB);
        var submitHandler = new SubmitWorkHandler(currentUser, clock, assignmentReader, submissions);
        var reopenHandler = new ReopenAssignmentHandler(
            assignmentStore,
            AllowReopenOn(offeringId).Object,
            clock);

        // 1. Dok je zadatak zatvoren, nova predaja se odbija.
        var rejectedWhileClosed = await submitHandler.HandleAsync(
            new SubmitWorkCommand(assignmentId, "Pokušaj dok je zatvoren", null));
        Assert.Multiple(() =>
        {
            Assert.That(rejectedWhileClosed.Success, Is.False);
            Assert.That(rejectedWhileClosed.ErrorCode, Is.EqualTo("AssignmentNotOpen"));
        });

        // 2. Nastavnik ponovo otvara prijem sa novim rokom 15.11.2026. 23:59.
        var reopenResult = await reopenHandler.HandleAsync(
            new ReopenAssignmentCommand(assignmentId, FutureDeadline));
        Assert.That(reopenResult.IsSuccess, Is.True);

        // 3. Ranija predaja Studenta A ostaje sačuvana i nepromenjena.
        Assert.Multiple(() =>
        {
            Assert.That(submissions.Items, Has.Count.EqualTo(1));
            Assert.That(submissions.Items[0].Id, Is.EqualTo(priorSubmission.Id));
            Assert.That(submissions.Items[0].StudentId, Is.EqualTo(studentA));
            Assert.That(submissions.Items[0].Text, Is.EqualTo("Rad predat pre zatvaranja"));
        });

        // 4. Student B sada uspešno predaje rad u okviru novog roka.
        clock.UtcNow = new DateTimeOffset(2026, 11, 13, 12, 0, 0, BelgradeOffset);
        var acceptedAfterReopen = await submitHandler.HandleAsync(
            new SubmitWorkCommand(assignmentId, "Rad nakon ponovnog otvaranja", null));
        Assert.Multiple(() =>
        {
            Assert.That(acceptedAfterReopen.Success, Is.True);
            Assert.That(submissions.Items, Has.Count.EqualTo(2));
        });

        // 5. Nakon isteka novog roka, predaja Studenta C se odbija.
        currentUser.StudentId = studentC;
        clock.UtcNow = new DateTimeOffset(2026, 11, 16, 0, 0, 0, BelgradeOffset);
        var rejectedAfterNewDeadline = await submitHandler.HandleAsync(
            new SubmitWorkCommand(assignmentId, "Zakasnela predaja", null));
        Assert.Multiple(() =>
        {
            Assert.That(rejectedAfterNewDeadline.Success, Is.False);
            Assert.That(rejectedAfterNewDeadline.ErrorCode, Is.EqualTo("DeadlinePassed"));
            Assert.That(submissions.Items, Has.Count.EqualTo(2));
        });
    }

    [Test]
    public void SystemClock_ReturnsUtcNowFromTimeProvider()
    {
        var fixedUtc = new DateTimeOffset(2026, 11, 12, 9, 0, 0, TimeSpan.Zero);
        var provider = new FixedTimeProvider(fixedUtc);
        var clock = new SystemClock(provider);

        Assert.That(clock.UtcNow, Is.EqualTo(fixedUtc));
    }

    private static Assignment CreateClosedAssignment()
    {
        return Assignment.CreateClosed(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Domaći 1",
            "Opis zadatka",
            "Uputstvo za izradu",
            OriginalDeadline);
    }

    private static Mock<IAssignmentReopenAccess> AllowReopenOn(Guid courseOfferingId)
    {
        var access = new Mock<IAssignmentReopenAccess>();
        access
            .Setup(x => x.CanReopenAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid checkedOfferingId, CancellationToken _) => checkedOfferingId == courseOfferingId);
        return access;
    }

    private static Mock<IClock> FixedClock(DateTimeOffset now)
    {
        var clock = new Mock<IClock>();
        clock.Setup(x => x.UtcNow).Returns(now);
        return clock;
    }

    private sealed class FakeAssignmentRepository : IAssignmentRepository
    {
        private readonly Guid? _assignmentId;
        private readonly Assignment? _assignment;

        public FakeAssignmentRepository(Guid? assignmentId = null, Assignment? assignment = null)
        {
            _assignmentId = assignmentId;
            _assignment = assignment;
        }

        public Assignment? SavedAssignment { get; private set; }

        public int SaveCallCount { get; private set; }

        public Task<Assignment?> FindAsync(
            Guid assignmentId,
            CancellationToken cancellationToken = default)
        {
            var result = assignmentId == _assignmentId ? _assignment : null;
            return Task.FromResult(result);
        }

        public Task SaveAsync(
            Assignment assignment,
            CancellationToken cancellationToken = default)
        {
            SavedAssignment = assignment;
            SaveCallCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemorySubmissionStore : ISubmissionRepository
    {
        public List<Submission> Items { get; } = new();

        public Task AddAsync(Submission submission)
        {
            Items.Add(submission);
            return Task.CompletedTask;
        }
    }

    private sealed class MutableClock : IClock
    {
        public MutableClock(DateTimeOffset utcNow) => UtcNow = utcNow;

        public DateTimeOffset UtcNow { get; set; }
    }

    private sealed class MutableCurrentUser : ICurrentUser
    {
        public MutableCurrentUser(Guid studentId) => StudentId = studentId;

        public Guid StudentId { get; set; }
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow) => _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }
}

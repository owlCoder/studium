using Application.Submissions;
using Domain.Submissions;
using Infrastructure.Submissions;
using NUnit.Framework;

namespace Tests.Infrastructure.Submissions;

[TestFixture]
public sealed class InMemorySubmissionRepositoryTests
{
    [Test]
    public async Task FindCurrentAsync_UsesBothAssignmentAndStudent()
    {
        var repository = new InMemorySubmissionRepository();
        var own = CreateSubmission(Guid.NewGuid(), Guid.NewGuid(), "Moj rad");
        var otherStudent = CreateSubmission(own.AssignmentId, Guid.NewGuid(), "Tuđi rad");
        var otherAssignment = CreateSubmission(Guid.NewGuid(), own.StudentId, "Drugi zadatak");

        Assert.That((await repository.AddAsync(own)).IsSuccess, Is.True);
        Assert.That((await repository.AddAsync(otherStudent)).IsSuccess, Is.True);
        Assert.That((await repository.AddAsync(otherAssignment)).IsSuccess, Is.True);

        Assert.That(await repository.FindCurrentAsync(own.AssignmentId, own.StudentId), Is.SameAs(own));
        Assert.That(await repository.FindCurrentAsync(otherStudent.AssignmentId, otherStudent.StudentId),
            Is.SameAs(otherStudent));
        Assert.That(await repository.FindCurrentAsync(otherAssignment.AssignmentId, otherAssignment.StudentId),
            Is.SameAs(otherAssignment));
        Assert.That(await repository.FindCurrentAsync(otherAssignment.AssignmentId, otherStudent.StudentId), Is.Null);
    }

    [Test]
    public async Task AddAsync_PreservesCurrentSubmissionWhenPairAlreadyExists()
    {
        var repository = new InMemorySubmissionRepository();
        var original = CreateSubmission(Guid.NewGuid(), Guid.NewGuid(), "Prvi rad");
        var duplicate = CreateSubmission(original.AssignmentId, original.StudentId, "Drugi rad");
        Assert.That((await repository.AddAsync(original)).IsSuccess, Is.True);

        var result = await repository.AddAsync(duplicate);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("DuplicateSubmission"));
        Assert.That(await repository.FindCurrentAsync(original.AssignmentId, original.StudentId), Is.SameAs(original));
    }

    [Test]
    public async Task GetOwnSubmissionHandler_ReadsActualRepositoryAndHidesOtherStudentsWork()
    {
        var repository = new InMemorySubmissionRepository();
        var studentId = Guid.NewGuid();
        var other = CreateSubmission(Guid.NewGuid(), Guid.NewGuid(), "Tuđi rad");
        Assert.That((await repository.AddAsync(other)).IsSuccess, Is.True);
        var handler = new GetOwnSubmissionHandler(new SignedInStudent(studentId), repository);

        var result = await handler.HandleAsync(other.AssignmentId);
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("SubmissionNotFound"));
        Assert.That(result.Value, Is.Null);

        var own = CreateSubmission(other.AssignmentId, studentId, "Moj rad");
        Assert.That((await repository.AddAsync(own)).IsSuccess, Is.True);

        var found = await handler.HandleAsync(own.AssignmentId);
        Assert.That(found.IsSuccess, Is.True);
        Assert.That(found.Value, Is.SameAs(own));
    }

    [Test]
    public async Task ReplaceAsync_NewSubmissionBecomesCurrent()
    {
        var repository = new InMemorySubmissionRepository();
        var original = CreateSubmission(Guid.NewGuid(), Guid.NewGuid(), "Prva verzija");
        var replacement = CreateSubmission(original.AssignmentId, original.StudentId, "Nova verzija");
        await repository.AddAsync(original);

        var result = await repository.ReplaceAsync(original, replacement);
        var current = await repository.FindCurrentAsync(original.AssignmentId, original.StudentId);

        // Posle zamene važeća je nova predaja.
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(current, Is.SameAs(replacement));
    }

    [Test]
    public async Task ReplaceAsync_StudentStillHasOnlyOneCurrentSubmission()
    {
        var repository = new InMemorySubmissionRepository();
        var original = CreateSubmission(Guid.NewGuid(), Guid.NewGuid(), "Prva verzija");
        var replacement = CreateSubmission(original.AssignmentId, original.StudentId, "Nova verzija");
        await repository.AddAsync(original);
        await repository.ReplaceAsync(original, replacement);

        // Obično dodavanje i dalje odbija drugu važeću predaju za isti zadatak.
        var another = CreateSubmission(original.AssignmentId, original.StudentId, "Treća verzija");
        var added = await repository.AddAsync(another);
        var current = await repository.FindCurrentAsync(original.AssignmentId, original.StudentId);

        Assert.That(added.IsSuccess, Is.False);
        Assert.That(added.Error!.Code, Is.EqualTo("DuplicateSubmission"));
        Assert.That(current, Is.SameAs(replacement));
    }

    [Test]
    public async Task ReplaceAsync_WhenCurrentIsNotTheStoredOne_KeepsPreviousSubmission()
    {
        var repository = new InMemorySubmissionRepository();
        var original = CreateSubmission(Guid.NewGuid(), Guid.NewGuid(), "Prva verzija");
        var second = CreateSubmission(original.AssignmentId, original.StudentId, "Druga verzija");
        var late = CreateSubmission(original.AssignmentId, original.StudentId, "Zakasnela verzija");
        await repository.AddAsync(original);
        await repository.ReplaceAsync(original, second);

        // Ova zamena misli da je "original" i dalje važeća, pa mora da bude odbijena.
        var result = await repository.ReplaceAsync(original, late);
        var current = await repository.FindCurrentAsync(original.AssignmentId, original.StudentId);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error!.Code, Is.EqualTo("SubmissionNotCurrent"));
        Assert.That(current, Is.SameAs(second));
    }

    [Test]
    public async Task ReplaceAsync_ForAnotherStudent_IsRejectedAndKeepsPreviousSubmission()
    {
        var repository = new InMemorySubmissionRepository();
        var original = CreateSubmission(Guid.NewGuid(), Guid.NewGuid(), "Moj rad");
        var otherStudent = CreateSubmission(original.AssignmentId, Guid.NewGuid(), "Tuđi rad");
        await repository.AddAsync(original);

        var result = await repository.ReplaceAsync(original, otherStudent);
        var current = await repository.FindCurrentAsync(original.AssignmentId, original.StudentId);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error!.Code, Is.EqualTo("SubmissionMismatch"));
        Assert.That(current, Is.SameAs(original));
    }

    private static Submission CreateSubmission(Guid assignmentId, Guid studentId, string text)
    {
        return Submission.Create(Guid.NewGuid(), assignmentId, studentId, text,
            new List<Attachment> { Attachment.Create("rad.pdf", "application/pdf", 1024).Value! },
            new DateTimeOffset(2026, 11, 23, 12, 0, 0, TimeSpan.Zero)).Value!;
    }

    private sealed class SignedInStudent : ICurrentUser
    {
        private readonly Guid _studentId;

        public Task<Guid> GetStudentIdAsync() => Task.FromResult(_studentId);

        public SignedInStudent(Guid studentId)
        {
            _studentId = studentId;
        }
    }
}

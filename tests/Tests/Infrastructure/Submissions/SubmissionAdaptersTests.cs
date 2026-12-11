using Application.Submissions;
using Domain.Enrollments;
using Domain.Submissions;
using Infrastructure.Repositories;
using Infrastructure.Submissions;
using NUnit.Framework;

namespace Tests.Infrastructure.Submissions;

[TestFixture]
public class SubmissionAdaptersTests
{
    [Test]
    public async Task ReplacedSubmission_IsCountedOnce()
    {
        var taskId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var reader = new InMemorySubmittedWorkReader();

        reader.Save(Submission.Create(Guid.NewGuid(), taskId, studentId, "Prva verzija", null, DateTimeOffset.UtcNow.AddHours(-1)).Value!);
        reader.Save(Submission.Create(Guid.NewGuid(), taskId, studentId, "Nova verzija", null, DateTimeOffset.UtcNow).Value!);

        var result = await reader.ListForTaskAsync(taskId);

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].ContentUrl, Is.EqualTo("Nova verzija"));
    }

    [Test]
    public async Task StudentFromOtherOffering_AndEndedEnrollment_AreNotVisible()
    {
        var targetOffering = Guid.NewGuid();
        var activeStudent = Guid.NewGuid();
        var endedStudent = Guid.NewGuid();
        var otherOfferingStudent = Guid.NewGuid();

        var ended = Enrollment.Create(Guid.NewGuid(), endedStudent, targetOffering, DateTimeOffset.UtcNow).Value!;
        ended.End();

        var repo = new EnrollmentRepository(new[]
        {
            Enrollment.Create(Guid.NewGuid(), activeStudent, targetOffering, DateTimeOffset.UtcNow).Value!,
            ended,
            Enrollment.Create(Guid.NewGuid(), otherOfferingStudent, Guid.NewGuid(), DateTimeOffset.UtcNow).Value!
        });

        var adapter = new OfferingStudentReaderAdapter(repo, new InMemoryStudentNameReader());
        var result = await adapter.ListActiveStudentsAsync(targetOffering);

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].MemberId, Is.EqualTo(activeStudent));
    }

    [Test]
    public async Task StudentWithoutSubmission_HasNoFictionalWork()
    {
        var offeringId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var studentWithWork = Guid.NewGuid();
        var studentWithoutWork = Guid.NewGuid();

        var repo = new EnrollmentRepository(new[]
        {
            Enrollment.Create(Guid.NewGuid(), studentWithWork, offeringId, DateTimeOffset.UtcNow).Value!,
            Enrollment.Create(Guid.NewGuid(), studentWithoutWork, offeringId, DateTimeOffset.UtcNow).Value!
        });

        var studentAdapter = new OfferingStudentReaderAdapter(repo, new InMemoryStudentNameReader());
        var workReader = new InMemorySubmittedWorkReader();
        workReader.Save(Submission.Create(Guid.NewGuid(), taskId, studentWithWork, "Rad", null, DateTimeOffset.UtcNow).Value!);

        var students = await studentAdapter.ListActiveStudentsAsync(offeringId);
        var works = await workReader.ListForTaskAsync(taskId);

        Assert.That(students, Has.Count.EqualTo(2));
        Assert.That(works, Has.Count.EqualTo(1));
        Assert.That(works.Any(w => w.StudentId == studentWithoutWork), Is.False);
    }
}
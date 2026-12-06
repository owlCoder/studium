using Application.CourseEnrollments;
using Infrastructure.CourseEnrollments;
using Infrastructure.Repositories;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class EnrollStudentConcurrencyTests
{
    [Test]
    public async Task HandleAsync_ParallelRequests_OnlyOneSucceeds()
    {
        var teacherId = Guid.NewGuid();
        var executionId = Guid.NewGuid();
        var studentId = Guid.NewGuid();

        var repo = new InMemoryCourseEnrollmentRepository();
        var access = new InMemoryOfferingAccessReader(new[] { (teacherId, executionId) });
        var handler = new EnrollStudentHandler(repo, access, TimeProvider.System);

        var command = new EnrollStudentCommand(teacherId, executionId, studentId);

        var results = await Task.WhenAll(
            Enumerable.Range(0, 10).Select(_ => Task.Run(() => handler.HandleAsync(command))));

        Assert.Multiple(() =>
        {
            Assert.That(results.Count(r => r.IsSuccess), Is.EqualTo(1));
            Assert.That(results.Count(r => r.Error == EnrollmentErrorCodes.AlreadyActiveEnrollment), Is.EqualTo(9));
        });
    }
}

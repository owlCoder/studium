using Application.CourseEnrollments;
using Domain.CourseEnrollments;
using Infrastructure.CourseEnrollments;
using Infrastructure.Repositories;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class EnrollStudentHandlerTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);

    private Guid _teacherId;
    private Guid _executionId;
    private InMemoryCourseEnrollmentRepository _repository = null!;
    private EnrollStudentHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _teacherId = Guid.NewGuid();
        _executionId = Guid.NewGuid();
        _repository = new InMemoryCourseEnrollmentRepository();
        var access = new InMemoryOfferingAccessReader(new[] { (_teacherId, _executionId) });
        _handler = new EnrollStudentHandler(_repository, access, new FixedTimeProvider(FixedNow));
    }

    [Test]
    public async Task HandleAsync_AssignedTeacher_ReturnsOkAndStoresActiveEnrollment()
    {
        var result = await _handler.HandleAsync(new EnrollStudentCommand(_teacherId, _executionId, Guid.NewGuid()));

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.Error, Is.Null);
            Assert.That(result.Value, Is.Not.EqualTo(Guid.Empty));
        });
        var stored = await _repository.GetByIdAsync(result.Value);
        Assert.That(stored!.IsActive, Is.True);
    }

    [Test]
    public async Task HandleAsync_UsesTimeProviderForEnrollmentDate()
    {
        var spy = new RecordingRepository();
        var access = new InMemoryOfferingAccessReader(new[] { (_teacherId, _executionId) });
        var handler = new EnrollStudentHandler(spy, access, new FixedTimeProvider(FixedNow));

        await handler.HandleAsync(new EnrollStudentCommand(_teacherId, _executionId, Guid.NewGuid()));

        Assert.That(spy.Last!.EnrolledAt, Is.EqualTo(FixedNow.UtcDateTime));
    }

    [Test]
    public async Task HandleAsync_TeacherNotAssignedToExecution_FailsAndDoesNotChangeState()
    {
        var result = await _handler.HandleAsync(new EnrollStudentCommand(Guid.NewGuid(), _executionId, Guid.NewGuid()));

        Assert.That(result.Error, Is.EqualTo(EnrollmentErrorCodes.NotTeacherOfOffering));
        Assert.That(await _repository.GetEnrollmentsByOfferingAsync(_executionId), Is.Empty,
            "Odbijen upis ne sme da promeni stanje.");
    }

    [Test]
    public async Task HandleAsync_EmptyTeacher_FailsWithNotAuthenticated()
    {
        var result = await _handler.HandleAsync(new EnrollStudentCommand(Guid.Empty, _executionId, Guid.NewGuid()));

        Assert.That(result.Error, Is.EqualTo(EnrollmentErrorCodes.NotAuthenticated));
    }

    [Test]
    public async Task HandleAsync_EmptyStudent_FailsWithInvalidEnrollmentData()
    {
        var result = await _handler.HandleAsync(new EnrollStudentCommand(_teacherId, _executionId, Guid.Empty));

        Assert.That(result.Error, Is.EqualTo(EnrollmentErrorCodes.InvalidEnrollmentData));
    }

    [Test]
    public async Task HandleAsync_SameStudentTwice_SecondFailsWithAlreadyActiveEnrollment()
    {
        var command = new EnrollStudentCommand(_teacherId, _executionId, Guid.NewGuid());

        var first = await _handler.HandleAsync(command);
        var second = await _handler.HandleAsync(command);

        Assert.Multiple(() =>
        {
            Assert.That(first.Success, Is.True);
            Assert.That(second.Error, Is.EqualTo(EnrollmentErrorCodes.AlreadyActiveEnrollment));
        });
        Assert.That(await _repository.GetEnrollmentsByOfferingAsync(_executionId), Has.Count.EqualTo(1));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class RecordingRepository : ICourseEnrollmentRepository
    {
        public CourseEnrollment? Last { get; private set; }

        public Task<bool> TryAddActiveEnrollmentAsync(CourseEnrollment enrollment, CancellationToken cancellationToken = default)
        {
            Last = enrollment;
            return Task.FromResult(true);
        }
    }
}

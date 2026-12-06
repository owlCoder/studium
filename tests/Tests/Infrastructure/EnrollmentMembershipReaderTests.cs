using Infrastructure.Access;
using Infrastructure.Repositories;
using NUnit.Framework;
using Enrollment = Domain.Enrollments.Enrollment;

namespace Tests.Infrastructure;

/// <summary>
/// US-11: članstvo se čita iz stvarnih upisa, a angažovanje iz pristupa izvođenju.
/// </summary>
[TestFixture]
public sealed class EnrollmentMembershipReaderTests
{
    private static readonly Guid Offering = Guid.NewGuid();
    private static readonly Guid OtherOffering = Guid.NewGuid();
    private static readonly Guid Student = Guid.NewGuid();
    private static readonly Guid Teacher = Guid.NewGuid();

    private Enrollment _enrollment = null!;
    private EnrollmentRepository _repository = null!;
    private EnrollmentMembershipReader _reader = null!;

    [SetUp]
    public void SetUp()
    {
        _enrollment = Enrollment.Create(Guid.NewGuid(), Student, Offering, DateTimeOffset.UtcNow).Value!;
        _repository = new EnrollmentRepository(new[] { _enrollment });
        var staff = new InMemoryOfferingAccessReader(new[] { (Teacher, Offering) });
        _reader = new EnrollmentMembershipReader(_repository, staff);
    }

    [Test]
    public async Task EnrolledStudent_IsMember()
    {
        Assert.That(await _reader.IsActiveStudentAsync(Student, Offering), Is.True);
    }

    [Test]
    public async Task TerminatedEnrollment_StopsAtNextCheck()
    {
        var before = await _reader.IsActiveStudentAsync(Student, Offering);

        var enrollment = await _repository.GetByIdAsync(_enrollment.Id);
        enrollment!.End();
        var after = await _reader.IsActiveStudentAsync(Student, Offering);

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.True);
            Assert.That(after, Is.False);
        });
    }

    [Test]
    public async Task Student_IsNotMemberOfOtherOffering()
    {
        Assert.That(await _reader.IsActiveStudentAsync(Student, OtherOffering), Is.False);
    }

    [Test]
    public async Task Teacher_IsEngagedOnlyOnOwnOffering()
    {
        var own = await _reader.IsEngagedStaffAsync(Teacher, Offering);
        var other = await _reader.IsEngagedStaffAsync(Teacher, OtherOffering);

        Assert.Multiple(() =>
        {
            Assert.That(own, Is.True);
            Assert.That(other, Is.False);
        });
    }

    [Test]
    public async Task Student_IsNotStaff()
    {
        Assert.That(await _reader.IsEngagedStaffAsync(Student, Offering), Is.False);
    }

    [Test]
    public async Task EmptyIds_AreNeverMembers()
    {
        var emptyUser = await _reader.IsActiveStudentAsync(Guid.Empty, Offering);
        var emptyOffering = await _reader.IsActiveStudentAsync(Student, Guid.Empty);
        var emptyStaff = await _reader.IsEngagedStaffAsync(Guid.Empty, Offering);

        Assert.Multiple(() =>
        {
            Assert.That(emptyUser, Is.False);
            Assert.That(emptyOffering, Is.False);
            Assert.That(emptyStaff, Is.False);
        });
    }
}

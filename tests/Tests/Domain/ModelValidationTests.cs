using Domain.Activities;
using Domain.Enrollments;
using Domain.Offerings;
using Domain.Staff;
using NUnit.Framework;

namespace Tests.Domain;

[TestFixture]
public sealed class ModelValidationTests
{
    [Test] // Ispravni modeli prolaze proveru.
    public void Validate_IspravniModeli_VracajuUspeh()
    {
        // Arrange
        var offeringId = Guid.NewGuid();

        // Act
        var results = new[]
        {
            new Activity(Guid.NewGuid(), offeringId, "assignment", true, DateTimeOffset.UtcNow).Validate(),
            new ActivitySubmission(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()).Validate(),
            new IndividualDeadline(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow).Validate(),
            new Offering(offeringId, Guid.NewGuid(), "2026/27").Validate(),
            new Membership(Guid.NewGuid(), Guid.NewGuid(), offeringId).Validate(),
            new TeachingAssignment(Guid.NewGuid(), offeringId, Guid.NewGuid(), Responsibility.Assistant).Validate(),
        };

        // Assert
        Assert.That(results.All(result => result.IsSuccess), Is.True);
    }

    [Test] // Neispravan model vraća kod greške, bez izuzetka.
    public void Validate_NeispravniModeli_VracajuKod()
    {
        // Act
        var activity = new Activity(Guid.NewGuid(), Guid.NewGuid(), "  ", true, DateTimeOffset.UtcNow).Validate();
        var submission = new ActivitySubmission(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty).Validate();
        var deadline = new IndividualDeadline(Guid.NewGuid(), Guid.Empty, DateTimeOffset.UtcNow).Validate();
        var offering = new Offering(Guid.NewGuid(), Guid.NewGuid(), "").Validate();
        var membership = new Membership(Guid.NewGuid(), Guid.Empty, Guid.NewGuid()).Validate();
        var assignment = new TeachingAssignment(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Responsibility.Unknown).Validate();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(activity.Error, Is.EqualTo(ActivityErrorCodes.ActivityTypeRequired));
            Assert.That(submission.Error, Is.EqualTo(ActivityErrorCodes.StudentRequired));
            Assert.That(deadline.Error, Is.EqualTo(ActivityErrorCodes.StudentRequired));
            Assert.That(offering.Error, Is.EqualTo(OfferingErrorCodes.AcademicYearRequired));
            Assert.That(membership.Error, Is.EqualTo(MembershipErrorCodes.StudentRequired));
            Assert.That(assignment.Error, Is.EqualTo(TeachingAssignmentErrorCodes.InvalidAssignment));
        });
    }
}

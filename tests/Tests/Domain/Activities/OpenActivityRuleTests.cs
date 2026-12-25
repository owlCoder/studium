using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Domain.Activities;
using Domain.Dashboard;
using NUnit.Framework;


namespace Tests.Domain.Activities;

[TestFixture]
public sealed class OpenActivityRuleTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 11, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Student = Guid.NewGuid();
    private static readonly Guid Offering = Guid.NewGuid();

    // Registar kao kod Milene (US-7.6): "assignment" je podržan, "quiz" nije.
    private static readonly OpenActivityRule Rule = new(new FeatureRegistry(new[]
    {
        new SupportedActivityType("assignment", FunctionalArea.Assignments, "/offerings/{offeringId}/assignments/{itemId}")
    }));

    private static Activity NewActivity(bool published = true, string type = "assignment") =>
    NewActivity(Now.AddDays(3), published, type);

    private static Activity NewActivity(DateTimeOffset deadline, bool published = true, string type = "assignment") =>
        new(Guid.NewGuid(), Offering, type, published, deadline);

    [Test]
    public void IsOpen_WhenPublishedWithFutureDeadlineAndNoSubmission_ReturnsTrue()
    {
        // Arrange
        var activity = NewActivity();

        // Act
        var isOpen = Rule.IsOpen(activity, Student, Array.Empty<ActivitySubmission>(), Now);

        // Assert
        Assert.That(isOpen, Is.True);
    }

    [Test]
    public void IsOpen_WhenNotPublished_ReturnsFalse()
    {
        // Arrange
        var activity = NewActivity(published: false);

        // Act
        var isOpen = Rule.IsOpen(activity, Student, Array.Empty<ActivitySubmission>(), Now);

        // Assert
        Assert.That(isOpen, Is.False);
    }

    [Test]
    public void IsOpen_WhenDeadlineHasPassed_ReturnsFalse()
    {
        // Arrange
        var activity = NewActivity(deadline: Now.AddMinutes(-1));

        // Act
        var isOpen = Rule.IsOpen(activity, Student, Array.Empty<ActivitySubmission>(), Now);

        // Assert
        Assert.That(isOpen, Is.False);
    }

    [Test] // Granični slučaj: u trenutku roka aktivnost više nije otvorena.
    public void IsOpen_WhenNowIsExactlyTheDeadline_ReturnsFalse()
    {
        // Arrange
        var activity = NewActivity(deadline: Now);

        // Act
        var isOpen = Rule.IsOpen(activity, Student, Array.Empty<ActivitySubmission>(), Now);

        // Assert
        Assert.That(isOpen, Is.False);
    }

    [Test]
    public void IsOpen_WhenStudentHasValidSubmission_ReturnsFalse()
    {
        // Arrange
        var activity = NewActivity();
        var submissions = new[] { new ActivitySubmission(Guid.NewGuid(), activity.Id, Student) };

        // Act
        var isOpen = Rule.IsOpen(activity, Student, submissions, Now);

        // Assert
        Assert.That(isOpen, Is.False);
    }

    [Test]
    public void IsOpen_WhenSubmissionIsWithdrawn_ReturnsTrue()
    {
        // Arrange
        var activity = NewActivity();
        var submissions = new[] { new ActivitySubmission(Guid.NewGuid(), activity.Id, Student, ActivitySubmissionState.Withdrawn) };

        // Act
        var isOpen = Rule.IsOpen(activity, Student, submissions, Now);

        // Assert
        Assert.That(isOpen, Is.True);
    }

    [Test]
    public void IsOpen_WhenOnlyAnotherStudentSubmitted_ReturnsTrue()
    {
        // Arrange
        var activity = NewActivity();
        var submissions = new[] { new ActivitySubmission(Guid.NewGuid(), activity.Id, Guid.NewGuid()) };

        // Act
        var isOpen = Rule.IsOpen(activity, Student, submissions, Now);

        // Assert
        Assert.That(isOpen, Is.True);
    }

    [TestCase("quiz")]
    [TestCase("team-assignment")]
    public void IsOpen_WhenTypeIsNotSupported_ReturnsFalse(string type)
    {
        // Arrange
        var activity = NewActivity(type: type);

        // Act
        var isOpen = Rule.IsOpen(activity, Student, Array.Empty<ActivitySubmission>(), Now);

        // Assert
        Assert.That(isOpen, Is.False);
    }

    [Test]
    public void IsOpen_WhenTypeDiffersOnlyInCaseAndSpaces_ReturnsTrue()
    {
        // Arrange
        var activity = NewActivity(type: "  Assignment ");

        // Act
        var isOpen = Rule.IsOpen(activity, Student, Array.Empty<ActivitySubmission>(), Now);

        // Assert
        Assert.That(isOpen, Is.True);
    }

    [Test]
    public void CountOpen_WhenSameActivityAppearsTwice_CountsItOnce()
    {
        // Arrange
        var activity = NewActivity();

        // Act
        var count = Rule.CountOpen(new[] { activity, activity }, Student, Array.Empty<ActivitySubmission>(), Now);

        // Assert
        Assert.That(count, Is.EqualTo(1));
    }
}

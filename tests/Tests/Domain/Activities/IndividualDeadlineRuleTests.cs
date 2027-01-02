using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Domain.Activities;
using Domain.Dashboard;
using NUnit.Framework;


namespace Tests.Domain.Activities;

/// <summary>US-7.9: pojedinačni rok studenta (ST-015) u pravilu otvorene aktivnosti.</summary>
[TestFixture]
public sealed class IndividualDeadlineRuleTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Student = Guid.NewGuid();
    private static readonly Guid Offering = Guid.NewGuid();

    private static readonly OpenActivityRule Rule = new(new FeatureRegistry(new[]
    {
        new SupportedActivityType("assignment", FunctionalArea.Assignments, "/offerings/{offeringId}/assignments/{itemId}")
    }));

    private static Activity ActivityWithDeadline(DateTimeOffset deadline) =>
        new(Guid.NewGuid(), Offering, "assignment", isPublished: true, deadline);

    [Test] // Test iz zadatka US-7.9
    public void IsOpen_WhenDeadlineIsExtended_ReturnsActivityToOpen()
    {
        // Arrange
        var activity = ActivityWithDeadline(Now.AddHours(-1));
        var extended = new[] { new IndividualDeadline(activity.Id, Student, Now.AddDays(2)) };

        // Act
        var withoutExtension = Rule.IsOpen(activity, Student, Array.Empty<ActivitySubmission>(), Now);
        var withExtension = Rule.IsOpen(activity, Student, Array.Empty<ActivitySubmission>(), extended, Now);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(withoutExtension, Is.False);
            Assert.That(withExtension, Is.True);
        });
    }

    [Test]
    public void IsOpen_WhenIndividualDeadlineIsEarlier_IndividualDeadlineWins()
    {
        // Arrange
        var activity = ActivityWithDeadline(Now.AddDays(5));
        var earlier = new[] { new IndividualDeadline(activity.Id, Student, Now.AddHours(-1)) };

        // Act
        var isOpen = Rule.IsOpen(activity, Student, Array.Empty<ActivitySubmission>(), earlier, Now);

        // Assert
        Assert.That(isOpen, Is.False);
    }

    [Test]
    public void IsOpen_WhenExtensionBelongsToAnotherStudent_IgnoresIt()
    {
        // Arrange
        var activity = ActivityWithDeadline(Now.AddHours(-1));
        var forOther = new[] { new IndividualDeadline(activity.Id, Guid.NewGuid(), Now.AddDays(2)) };

        // Act
        var isOpen = Rule.IsOpen(activity, Student, Array.Empty<ActivitySubmission>(), forOther, Now);

        // Assert
        Assert.That(isOpen, Is.False);
    }

    [Test]
    public void IsOpen_WhenExtensionBelongsToAnotherActivity_IgnoresIt()
    {
        // Arrange
        var activity = ActivityWithDeadline(Now.AddHours(-1));
        var forOtherActivity = new[] { new IndividualDeadline(Guid.NewGuid(), Student, Now.AddDays(2)) };

        // Act
        var isOpen = Rule.IsOpen(activity, Student, Array.Empty<ActivitySubmission>(), forOtherActivity, Now);

        // Assert
        Assert.That(isOpen, Is.False);
    }

    [Test]
    public void IsOpen_WhenExtendedButAlreadySubmitted_ReturnsFalse()
    {
        // Arrange
        var activity = ActivityWithDeadline(Now.AddHours(-1));
        var extended = new[] { new IndividualDeadline(activity.Id, Student, Now.AddDays(2)) };
        var submitted = new[] { new ActivitySubmission(Guid.NewGuid(), activity.Id, Student) };

        // Act
        var isOpen = Rule.IsOpen(activity, Student, submitted, extended, Now);

        // Assert
        Assert.That(isOpen, Is.False);
    }

    [Test]
    public void EffectiveDeadline_WhenNoExtension_ReturnsCommonDeadline()
    {
        // Arrange
        var activity = ActivityWithDeadline(Now.AddDays(1));

        // Act
        var deadline = OpenActivityRule.EffectiveDeadline(activity, Student, Array.Empty<IndividualDeadline>());

        // Assert
        Assert.That(deadline, Is.EqualTo(activity.Deadline));
    }

    [Test] // Granični slučaj: dva pojedinačna roka greškom; važi najkasniji.
    public void EffectiveDeadline_WhenTwoExtensionsExist_ReturnsLatest()
    {
        // Arrange
        var activity = ActivityWithDeadline(Now);
        var extensions = new[]
        {
            new IndividualDeadline(activity.Id, Student, Now.AddDays(1)),
            new IndividualDeadline(activity.Id, Student, Now.AddDays(3))
        };

        // Act
        var deadline = OpenActivityRule.EffectiveDeadline(activity, Student, extensions);

        // Assert
        Assert.That(deadline, Is.EqualTo(Now.AddDays(3)));
    }
}

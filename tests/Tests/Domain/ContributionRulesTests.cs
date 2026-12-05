using NUnit.Framework;
using Domain.Models;

namespace Tests.Domain;

[TestFixture]
public sealed class ContributionRulesTests
{
    private static List<Guid> ExistingTasks() =>
        new() { ContributionIds.Of(1), ContributionIds.Of(2), ContributionIds.Of(3) };

    [Test]
    public void CanCreateContribution_ReturnsTrue_WhenTaskExists()
    {
        var existingTasks = ExistingTasks();

        var result = ContributionRules.CanCreateContribution(ContributionIds.Of(2), existingTasks, out var error);

        Assert.That(result, Is.True);
        Assert.That(error, Is.Empty);
    }

    [Test]
    public void CanCreateContribution_ReturnsFalse_WhenTaskDoesNotExist()
    {
        var existingTasks = ExistingTasks();

        var result = ContributionRules.CanCreateContribution(ContributionIds.Of(99), existingTasks, out var error);

        Assert.That(result, Is.False);
        Assert.That(error, Does.Contain("ne postoji"));
    }

    [Test]
    public void CanCreateContribution_ReturnsFalse_WhenTaskIdIsInvalid()
    {
        var existingTasks = ExistingTasks();

        var result = ContributionRules.CanCreateContribution(Guid.Empty, existingTasks, out var error);

        Assert.That(result, Is.False);
        Assert.That(error, Is.Not.Empty);
    }

    [TestCase(1, true)]
    [TestCase(2, true)]
    [TestCase(3, true)]
    [TestCase(99, false)]
    [TestCase(0, false)]
    public void CanCreateContribution_ChecksTaskId(int taskNumber, bool expected)
    {
        var existingTasks = ExistingTasks();

        var result = ContributionRules.CanCreateContribution(ContributionIds.Of(taskNumber), existingTasks, out var error);

        TestContext.Out.WriteLine(error);
        Assert.That(result, Is.EqualTo(expected), error);
    }
}

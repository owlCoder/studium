using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Application.Activities;
using Domain.Activities;
using Infrastructure.Activities;
using NUnit.Framework;

namespace Tests.Infrastructure.Activities;

/// <summary>US-7.9: memorijski izvor pojedinačnih rokova.</summary>
[TestFixture]
public sealed class InMemoryActivityStoreIndividualDeadlineTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);

    [Test] // Negativan scenario: rok za nepostojeću aktivnost se ne upisuje.
    public async Task SetIndividualDeadline_WhenActivityDoesNotExist_ReturnsActivityNotFoundAndStoresNothing()
    {
        // Arrange
        var store = new InMemoryActivityStore();
        var student = Guid.NewGuid();

        // Act
        var result = store.SetIndividualDeadline(new IndividualDeadline(Guid.NewGuid(), student, Now));
        var stored = await store.ListIndividualDeadlinesAsync(student, Guid.NewGuid());

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(OpenActivityErrorCodes.ActivityNotFound));
            Assert.That(stored, Is.Empty);
        });
    }

    [Test] // Negativan scenario: rok bez studenta se ne upisuje.
    public void SetIndividualDeadline_WhenStudentIsMissing_ReturnsStudentRequired()
    {
        // Arrange
        var store = new InMemoryActivityStore();
        var task = new Activity(Guid.NewGuid(), Guid.NewGuid(), "assignment", true, Now);
        store.AddActivity(task);

        // Act
        var result = store.SetIndividualDeadline(new IndividualDeadline(task.Id, Guid.Empty, Now.AddDays(1)));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(OpenActivityErrorCodes.StudentRequired));
        });
    }

    [Test]
    public async Task SetIndividualDeadline_WhenSetTwiceForSameStudentAndActivity_KeepsOnlyNewest()
    {
        // Arrange
        var store = new InMemoryActivityStore();
        var offering = Guid.NewGuid();
        var student = Guid.NewGuid();
        var task = new Activity(Guid.NewGuid(), offering, "assignment", true, Now);
        store.AddActivity(task);

        // Act
        var first = store.SetIndividualDeadline(new IndividualDeadline(task.Id, student, Now.AddDays(1)));
        var second = store.SetIndividualDeadline(new IndividualDeadline(task.Id, student, Now.AddDays(4)));
        var result = await store.ListIndividualDeadlinesAsync(student, offering);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(first.IsSuccess, Is.True);
            Assert.That(second.IsSuccess, Is.True);
            Assert.That(result.Select(d => d.Deadline), Is.EqualTo(new[] { Now.AddDays(4) }));
        });
    }

    [Test]
    public async Task ListIndividualDeadlinesAsync_WhenOthersHaveDeadlines_ReturnsOnlyThatStudentOnThatOffering()
    {
        // Arrange
        var store = new InMemoryActivityStore();
        var offering = Guid.NewGuid();
        var student = Guid.NewGuid();
        var mine = new Activity(Guid.NewGuid(), offering, "assignment", true, Now);
        var otherOffering = new Activity(Guid.NewGuid(), Guid.NewGuid(), "assignment", true, Now);
        store.AddActivity(mine);
        store.AddActivity(otherOffering);
        store.SetIndividualDeadline(new IndividualDeadline(mine.Id, student, Now.AddDays(1)));
        store.SetIndividualDeadline(new IndividualDeadline(otherOffering.Id, student, Now.AddDays(1)));
        store.SetIndividualDeadline(new IndividualDeadline(mine.Id, Guid.NewGuid(), Now.AddDays(1)));

        // Act
        var result = await store.ListIndividualDeadlinesAsync(student, offering);

        // Assert
        Assert.That(result.Select(d => d.ActivityId), Is.EqualTo(new[] { mine.Id }));
    }
}

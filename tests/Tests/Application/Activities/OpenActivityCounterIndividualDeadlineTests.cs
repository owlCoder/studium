using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Activities;
using Domain.Activities;
using Domain.Dashboard;
using Infrastructure.Activities;
using NUnit.Framework;


namespace Tests.Application.Activities;

/// <summary>US-7.9: brojač otvorenih aktivnosti primenjuje pojedinačni rok studenta (ST-015).</summary>
[TestFixture]
public sealed class OpenActivityCounterIndividualDeadlineTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);

    private static FeatureRegistry Registry() => new(new[]
    {
        new SupportedActivityType("assignment", FunctionalArea.Assignments, "/offerings/{offeringId}/assignments/{itemId}")
    });

    private Guid _student;
    private Guid _offering;
    private InMemoryActivityStore _store = new();
    private OpenActivityCounter _counter = new(new InMemoryActivityStore(), new InMemoryActivityStore(), new InMemoryActivityStore(), Registry(), new FixedTimeProvider(Now));

    [SetUp]
    public void SetUp()
    {
        _student = Guid.NewGuid();
        _offering = Guid.NewGuid();
        _store = new InMemoryActivityStore();
        _counter = new OpenActivityCounter(_store, _store, _store, Registry(), new FixedTimeProvider(Now));
    }

    [Test] // Test iz zadatka US-7.9
    public async Task CountOpenAsync_WhenDeadlineIsExtended_ReturnsTaskToOpen()
    {
        // Arrange
        var task = new Activity(Guid.NewGuid(), _offering, "assignment", true, Now.AddHours(-2));
        _store.AddActivity(task);

        // Act
        var before = await _counter.CountOpenAsync(_student, _offering);
        _store.SetIndividualDeadline(new IndividualDeadline(task.Id, _student, Now.AddDays(3)));
        var after = await _counter.CountOpenAsync(_student, _offering);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(before.Value, Is.EqualTo(0), "Zajednički rok je prošao.");
            Assert.That(after.Value, Is.EqualTo(1), "Produžen rok vraća zadatak u otvorene.");
        });
    }

    [Test]
    public async Task CountOpenAsync_WhenOneStudentGetsExtension_OtherStudentCountIsUnchanged()
    {
        // Arrange
        var other = Guid.NewGuid();
        var task = new Activity(Guid.NewGuid(), _offering, "assignment", true, Now.AddHours(-2));
        _store.AddActivity(task);
        _store.SetIndividualDeadline(new IndividualDeadline(task.Id, _student, Now.AddDays(3)));

        // Act
        var mine = await _counter.CountOpenAsync(_student, _offering);
        var theirs = await _counter.CountOpenAsync(other, _offering);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(mine.Value, Is.EqualTo(1));
            Assert.That(theirs.Value, Is.EqualTo(0));
        });
    }

    [Test] // Konstruktor iz US-7.3 (bez ST-015) i dalje radi i primenjuje samo zajednički rok.
    public async Task CountOpenAsync_WhenCounterHasNoDeadlineSource_UsesCommonDeadline()
    {
        // Arrange
        var task = new Activity(Guid.NewGuid(), _offering, "assignment", true, Now.AddHours(-2));
        _store.AddActivity(task);
        _store.SetIndividualDeadline(new IndividualDeadline(task.Id, _student, Now.AddDays(3)));
        var withoutSt015 = new OpenActivityCounter(_store, _store, Registry(), new FixedTimeProvider(Now));

        // Act
        var result = await withoutSt015.CountOpenAsync(_student, _offering);

        // Assert
        Assert.That(result.Value, Is.EqualTo(0));
    }
}

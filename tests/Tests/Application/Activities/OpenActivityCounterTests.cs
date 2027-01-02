using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Application.Activities;
using Domain.Activities;
using Domain.Dashboard;
using Infrastructure.Activities;
using Moq;
using NUnit.Framework;


namespace Tests.Application.Activities;

[TestFixture]
public sealed class OpenActivityCounterTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 11, 12, 0, 0, TimeSpan.Zero);
    private const string Assignment = "assignment";

    // Milenin registar (US-7.6): podržan je samo "assignment".
    private static FeatureRegistry Registry() => new(new[]
    {
        new SupportedActivityType(Assignment, FunctionalArea.Assignments, "/offerings/{offeringId}/assignments/{itemId}")
    });

    private Guid _student;
    private Guid _offering;
    private InMemoryActivityStore _store = new();
    private OpenActivityCounter _counter = new(new InMemoryActivityStore(), new InMemoryActivityStore(), Registry(), new FixedTimeProvider(Now));

    [SetUp]
    public void SetUp()
    {
        _student = Guid.NewGuid();
        _offering = Guid.NewGuid();
        _store = new InMemoryActivityStore();
        _counter = new OpenActivityCounter(_store, _store, Registry(), new FixedTimeProvider(Now));
    }

    [Test] // Test iz zadatka US-7.3
    public async Task CountOpenAsync_WhenOneOpenTaskIsSubmitted_ChangesFromOneToZero()
    {
        // Arrange
        var task = new Activity(Guid.NewGuid(), _offering, Assignment, isPublished: true, deadline: Now.AddDays(7));
        _store.AddActivity(task);

        // Act
        var before = await _counter.CountOpenAsync(_student, _offering);
        _store.AddSubmission(new ActivitySubmission(Guid.NewGuid(), task.Id, _student));
        var after = await _counter.CountOpenAsync(_student, _offering);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(before.IsSuccess, Is.True);
            Assert.That(before.Value, Is.EqualTo(1));
            Assert.That(after.Value, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task CountOpenAsync_WhenTypesAreMixed_CountsOnlySupportedTypes()
    {
        // Arrange
        _store.AddActivity(new Activity(Guid.NewGuid(), _offering, Assignment, true, Now.AddDays(1)));
        _store.AddActivity(new Activity(Guid.NewGuid(), _offering, "team-assignment", true, Now.AddDays(1)));
        _store.AddActivity(new Activity(Guid.NewGuid(), _offering, "quiz", true, Now.AddDays(1)));

        // Act
        var result = await _counter.CountOpenAsync(_student, _offering);

        // Assert
        Assert.That(result.Value, Is.EqualTo(1));
    }

    [Test]
    public async Task CountOpenAsync_WhenAnotherOfferingHasActivities_CountsOnlyRequestedOffering()
    {
        // Arrange
        _store.AddActivity(new Activity(Guid.NewGuid(), _offering, Assignment, true, Now.AddDays(1)));
        _store.AddActivity(new Activity(Guid.NewGuid(), Guid.NewGuid(), Assignment, true, Now.AddDays(1)));

        // Act
        var result = await _counter.CountOpenAsync(_student, _offering);

        // Assert
        Assert.That(result.Value, Is.EqualTo(1));
    }

    [Test]
    public async Task CountOpenAsync_WhenUnpublishedOrExpired_CountsZero()
    {
        // Arrange
        _store.AddActivity(new Activity(Guid.NewGuid(), _offering, Assignment, false, Now.AddDays(1)));
        _store.AddActivity(new Activity(Guid.NewGuid(), _offering, Assignment, true, Now.AddDays(-1)));

        // Act
        var result = await _counter.CountOpenAsync(_student, _offering);

        // Assert
        Assert.That(result.Value, Is.EqualTo(0));
    }

    [Test]
    public async Task CountOpenAsync_WhenOfferingHasNoActivities_ReturnsSuccessWithZero()
    {
        // Act
        var result = await _counter.CountOpenAsync(_student, _offering);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Error, Is.Empty);
            Assert.That(result.Value, Is.EqualTo(0));
        });
    }

    [Test] // Negativan scenario: prazan ID studenta je očekivani neuspeh, bez izuzetka.
    public async Task CountOpenAsync_WhenStudentIdIsEmpty_ReturnsStudentRequired()
    {
        // Act
        var result = await _counter.CountOpenAsync(Guid.Empty, _offering);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(OpenActivityErrorCodes.StudentRequired));
            Assert.That(result.Value, Is.EqualTo(0));
        });
    }

    [Test] // Negativan scenario: prazan ID izvođenja je očekivani neuspeh, bez izuzetka.
    public async Task CountOpenAsync_WhenOfferingIdIsEmpty_ReturnsOfferingRequired()
    {
        // Act
        var result = await _counter.CountOpenAsync(_student, Guid.Empty);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(OpenActivityErrorCodes.OfferingRequired));
            Assert.That(result.Value, Is.EqualTo(0));
        });
    }

    [Test] // Negativan scenario: otkazan zahtev vraća kod i ne čita izvore.
    public async Task CountOpenAsync_WhenRequestIsCancelled_ReturnsRequestCancelledWithoutReading()
    {
        // Arrange
        var activities = new Mock<IActivityReader>();
        var submissions = new Mock<IActivitySubmissionReader>();
        var counter = new OpenActivityCounter(activities.Object, submissions.Object, Registry(), new FixedTimeProvider(Now));
        using var source = new CancellationTokenSource();
        source.Cancel();

        // Act
        var result = await counter.CountOpenAsync(_student, _offering, source.Token);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(OpenActivityErrorCodes.RequestCancelled));
            Assert.That(result.Value, Is.EqualTo(0));
        });
        activities.Verify(x => x.ListForOfferingAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        submissions.Verify(x => x.ListForStudentAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test] // Broj se ne kešira: svaki poziv ponovo čita izvor.
    public async Task CountOpenAsync_WhenCalledTwice_ReadsSourcesTwice()
    {
        // Arrange
        var activities = new Mock<IActivityReader>();
        activities.Setup(x => x.ListForOfferingAsync(_offering, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Activity>());
        var submissions = new Mock<IActivitySubmissionReader>();
        submissions.Setup(x => x.ListForStudentAsync(_student, _offering, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ActivitySubmission>());
        var counter = new OpenActivityCounter(activities.Object, submissions.Object, Registry(), new FixedTimeProvider(Now));

        // Act
        await counter.CountOpenAsync(_student, _offering);
        await counter.CountOpenAsync(_student, _offering);

        // Assert
        activities.Verify(x => x.ListForOfferingAsync(_offering, It.IsAny<CancellationToken>()), Times.Exactly(2));
        submissions.Verify(x => x.ListForStudentAsync(_student, _offering, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}

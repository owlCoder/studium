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

[TestFixture]
public sealed class InMemoryActivityStoreTests
{
    private static readonly DateTimeOffset Deadline = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Test]
    public void AddActivity_WhenActivityIsValid_ReturnsSuccess()
    {
        // Arrange
        var store = new InMemoryActivityStore();

        // Act
        var result = store.AddActivity(new Activity(Guid.NewGuid(), Guid.NewGuid(), "assignment", true, Deadline));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Error, Is.Empty);
        });
    }

    [Test] // Negativni scenariji: neispravna aktivnost se ne upisuje i vraća kod.
    public async Task AddActivity_WhenIdOfferingOrTypeIsMissing_ReturnsCodeAndStoresNothing()
    {
        // Arrange
        var store = new InMemoryActivityStore();
        var offering = Guid.NewGuid();

        // Act
        var noId = store.AddActivity(new Activity(Guid.Empty, offering, "assignment", true, Deadline));
        var noOffering = store.AddActivity(new Activity(Guid.NewGuid(), Guid.Empty, "assignment", true, Deadline));
        var noType = store.AddActivity(new Activity(Guid.NewGuid(), offering, " ", true, Deadline));
        var stored = await store.ListForOfferingAsync(offering);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(noId.Error, Is.EqualTo(OpenActivityErrorCodes.ActivityRequired));
            Assert.That(noOffering.Error, Is.EqualTo(OpenActivityErrorCodes.OfferingRequired));
            Assert.That(noType.Error, Is.EqualTo(OpenActivityErrorCodes.ActivityTypeRequired));
            Assert.That(stored, Is.Empty);
        });
    }

    [Test]
    public void AddSubmission_WhenActivityExists_ReturnsSuccess()
    {
        // Arrange
        var store = new InMemoryActivityStore();
        var task = new Activity(Guid.NewGuid(), Guid.NewGuid(), "assignment", true, Deadline);
        store.AddActivity(task);

        // Act
        var result = store.AddSubmission(new ActivitySubmission(Guid.NewGuid(), task.Id, Guid.NewGuid()));

        // Assert
        Assert.That(result.IsSuccess, Is.True);
    }

    [Test] // Negativan scenario: predaja za nepostojeću aktivnost se ne upisuje.
    public async Task AddSubmission_WhenActivityDoesNotExist_ReturnsActivityNotFoundAndStoresNothing()
    {
        // Arrange
        var store = new InMemoryActivityStore();
        var student = Guid.NewGuid();

        // Act
        var result = store.AddSubmission(new ActivitySubmission(Guid.NewGuid(), Guid.NewGuid(), student));
        var stored = await store.ListForStudentAsync(student, Guid.NewGuid());

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(OpenActivityErrorCodes.ActivityNotFound));
            Assert.That(stored, Is.Empty);
        });
    }

    [Test]
    public void AddSubmission_WhenIdOrStudentIsMissing_ReturnsCode()
    {
        // Arrange
        var store = new InMemoryActivityStore();
        var task = new Activity(Guid.NewGuid(), Guid.NewGuid(), "assignment", true, Deadline);
        store.AddActivity(task);

        // Act
        var noId = store.AddSubmission(new ActivitySubmission(Guid.Empty, task.Id, Guid.NewGuid()));
        var noStudent = store.AddSubmission(new ActivitySubmission(Guid.NewGuid(), task.Id, Guid.Empty));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(noId.Error, Is.EqualTo(OpenActivityErrorCodes.SubmissionRequired));
            Assert.That(noStudent.Error, Is.EqualTo(OpenActivityErrorCodes.StudentRequired));
        });
    }

    [Test]
    public async Task ListForStudentAsync_WhenOthersHaveSubmissions_ReturnsOnlyThatStudentOnThatOffering()
    {
        // Arrange
        var store = new InMemoryActivityStore();
        var offering = Guid.NewGuid();
        var student = Guid.NewGuid();
        var a1 = new Activity(Guid.NewGuid(), offering, "assignment", true, Deadline);
        var a2 = new Activity(Guid.NewGuid(), Guid.NewGuid(), "assignment", true, Deadline);
        store.AddActivity(a1);
        store.AddActivity(a2);
        store.AddSubmission(new ActivitySubmission(Guid.NewGuid(), a1.Id, student));
        store.AddSubmission(new ActivitySubmission(Guid.NewGuid(), a2.Id, student));
        store.AddSubmission(new ActivitySubmission(Guid.NewGuid(), a1.Id, Guid.NewGuid()));

        // Act
        var result = await store.ListForStudentAsync(student, offering);

        // Assert
        Assert.That(result.Select(s => s.ActivityId), Is.EqualTo(new[] { a1.Id }));
    }

    [Test] // Čitanje iz memorije je trenutno; otkazan zahtev ne izaziva izuzetak.
    public async Task ListForOfferingAsync_WhenRequestIsCancelled_DoesNotThrow()
    {
        // Arrange
        var store = new InMemoryActivityStore();
        var offering = Guid.NewGuid();
        store.AddActivity(new Activity(Guid.NewGuid(), offering, "assignment", true, Deadline));
        using var source = new CancellationTokenSource();
        source.Cancel();

        // Act
        var result = await store.ListForOfferingAsync(offering, source.Token);

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
    }
}

using System;
using System.Threading;
using System.Threading.Tasks;

using Domain.Courses;
using Domain.Common;
using Infrastructure.Courses;


using NUnit.Framework;

namespace Tests.Infrastructure.Courses;

[TestFixture]
public sealed class InMemoryCourseCreationRepositoryTests
{
    [Test]
    public async Task ExistsByCodeAsync_ReturnsFalse_WhenCourseDoesNotExist()
    {
        var store = new InMemoryCourseStore();
        var repository = new InMemoryCourseCreationRepository(store);

        var result = await repository.ExistsByCodeAsync("ERS");

        Assert.That(result, Is.False);
    }

    [Test]
    public async Task AddAsync_StoresCourse()
    {
        var store = new InMemoryCourseStore();
        var repository = new InMemoryCourseCreationRepository(store);

        var course = new Course(
            Guid.NewGuid(),
            "ERS",
            "Elementi razvoja softvera",
            "Opis predmeta");

        await repository.AddAsync(course);

        var exists = await repository.ExistsByCodeAsync("ERS");

        Assert.That(exists, Is.True);
    }

    [Test]
    public async Task ExistsByCodeAsync_IgnoresCaseAndWhitespace()
    {
        var store = new InMemoryCourseStore();
        var repository = new InMemoryCourseCreationRepository(store);

        var course = new Course(
            Guid.NewGuid(),
            "ERS",
            "Elementi razvoja softvera",
            "Opis predmeta");

        await repository.AddAsync(course);

        var exists = await repository.ExistsByCodeAsync(" ers ");

        Assert.That(exists, Is.True);
    }

    [Test]
    public async Task AddAsync_RejectsDuplicateCode()
    {
        var store = new InMemoryCourseStore();
        var repository = new InMemoryCourseCreationRepository(store);

        var firstCourse = new Course(
            Guid.NewGuid(), "ERS", "Elementi razvoja softvera", "Prvi predmet");

        var secondCourse = new Course(
            Guid.NewGuid(), "ers", "Drugi predmet", "Drugi opis");

        await repository.AddAsync(firstCourse);

        var result = await repository.AddAsync(secondCourse);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("već postoji"));

        Assert.That(await repository.ExistsByCodeAsync("ERS"), Is.True);
    }

    [Test]
    public async Task AddAsync_RejectsDuplicateId()
    {
        var store = new InMemoryCourseStore();
        var repository = new InMemoryCourseCreationRepository(store);

        var id = Guid.NewGuid();

        var firstCourse = new Course(
            id, "ERS", "Elementi razvoja softvera", "Opis");

        var secondCourse = new Course(
            id, "OIB", "Osnove informacionih bezbednosti", "Opis");

        await repository.AddAsync(firstCourse);

        var result = await repository.AddAsync(secondCourse);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("identifikator"));
    }

    [Test]
    public async Task RepositoriesUsingSameStore_ShareCourses()
    {
        var store = new InMemoryCourseStore();

        var firstRepository =
            new InMemoryCourseCreationRepository(store);

        var secondRepository =
            new InMemoryCourseCreationRepository(store);

        var course = new Course(
            Guid.NewGuid(),
            "ERS",
            "Elementi razvoja softvera",
            "Opis");

        await firstRepository.AddAsync(course);

        var exists = await secondRepository.ExistsByCodeAsync("ERS");

        Assert.That(exists, Is.True);
    }

    [Test]
    public async Task AddAsync_ConcurrentRequestsWithSameCode_OnlyOneSucceeds()
    {
        var store = new InMemoryCourseStore();
        var repository = new InMemoryCourseCreationRepository(store);

        var firstCourse = new Course(Guid.NewGuid(), "ERS", "Predmet 1", "Opis 1");
        var secondCourse = new Course(Guid.NewGuid(), "ERS", "Predmet 2", "Opis 2");

        var results = await Task.WhenAll(repository.AddAsync(firstCourse), repository.AddAsync(secondCourse));

        Assert.That(results[0].IsSuccess ^ results[1].IsSuccess, Is.True);
        Assert.That(results[0].IsFailure || results[1].IsFailure, Is.True);

        var failure = results[0].IsFailure ? results[0] : results[1];
        Assert.That(failure.ErrorCode, Is.EqualTo(CourseErrorCodes.DuplicateCourseCode));
    }


    [Test]
    public void AddAsync_ThrowsWhenOperationIsCancelled()
    {
        var store = new InMemoryCourseStore();
        var repository = new InMemoryCourseCreationRepository(store);

        using var cancellationTokenSource = new CancellationTokenSource();

        cancellationTokenSource.Cancel();

        var course = new Course(
            Guid.NewGuid(),
            "ERS",
            "Elementi razvoja softvera",
            "Opis");

        Assert.ThrowsAsync<OperationCanceledException>(
            async () => await repository.AddAsync(
                course,
                cancellationTokenSource.Token));
    }
}

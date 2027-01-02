using System;
using System.Threading;
using System.Threading.Tasks;
using Application.Courses;
using Domain.Courses;
using Infrastructure.Courses;
using NUnit.Framework;

namespace Tests.Infrastructure.Courses;

[TestFixture]
public sealed class InMemoryCourseCreationRepositoryTests
{
    [Test]
    public async Task TryExistsByCodeAsync_ReturnsFalseWhenCourseDoesNotExist()
    {
        var store = new InMemoryCourseStore();

        var repository =
            new InMemoryCourseCreationRepository(store);

        var result = await repository.TryExistsByCodeAsync("ERS");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.False);
    }

    [Test]
    public async Task TryAddAsync_StoresCourse()
    {
        var store = new InMemoryCourseStore();

        var repository =
            new InMemoryCourseCreationRepository(store);

        var course = new Course(
            Guid.NewGuid(),
            "ERS",
            "Elementi razvoja softvera",
            "Opis predmeta");

        var result = await repository.TryAddAsync(course);

        var exists =
            await repository.TryExistsByCodeAsync("ERS");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(exists.IsSuccess, Is.True);
        Assert.That(exists.Value, Is.True);
    }

    [Test]
    public async Task TryExistsByCodeAsync_IgnoresCaseAndWhitespace()
    {
        var store = new InMemoryCourseStore();

        var repository =
            new InMemoryCourseCreationRepository(store);

        var course = new Course(
            Guid.NewGuid(),
            "ERS",
            "Elementi razvoja softvera",
            "Opis predmeta");

        await repository.TryAddAsync(course);

        var exists =
            await repository.TryExistsByCodeAsync(" ers ");

        Assert.That(exists.IsSuccess, Is.True);
        Assert.That(exists.Value, Is.True);
    }

    [Test]
    public async Task TryAddAsync_ReturnsFailureForDuplicateCode()
    {
        var store = new InMemoryCourseStore();

        var repository =
            new InMemoryCourseCreationRepository(store);

        var firstCourse = new Course(
            Guid.NewGuid(),
            "ERS",
            "Elementi razvoja softvera",
            "Prvi predmet");

        var secondCourse = new Course(
            Guid.NewGuid(),
            "ers",
            "Drugi predmet",
            "Drugi opis");

        var first = await repository.TryAddAsync(firstCourse);

        var second = await repository.TryAddAsync(secondCourse);

        Assert.That(first.IsSuccess, Is.True);
        Assert.That(second.IsFailure, Is.True);

        Assert.That(
            second.Error,
            Is.EqualTo(CreateCourseErrorCodes.DuplicateCourseCode));

        Assert.That(
            (await repository.TryExistsByCodeAsync("ERS")).Value,
            Is.True);
    }

    [Test]
    public async Task TryAddAsync_ReturnsFailureForDuplicateId()
    {
        var store = new InMemoryCourseStore();

        var repository =
            new InMemoryCourseCreationRepository(store);

        var id = Guid.NewGuid();

        var firstCourse = new Course(
            id,
            "ERS",
            "Elementi razvoja softvera",
            "Opis");

        var secondCourse = new Course(
            id,
            "OIB",
            "Osnove informacione bezbednosti",
            "Opis");

        var first = await repository.TryAddAsync(firstCourse);

        var second = await repository.TryAddAsync(secondCourse);

        Assert.That(first.IsSuccess, Is.True);
        Assert.That(second.IsFailure, Is.True);

        Assert.That(
            second.Error,
            Is.EqualTo(CreateCourseErrorCodes.DuplicateCourseId));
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

        var saved = await firstRepository.TryAddAsync(course);

        var exists =
            await secondRepository.TryExistsByCodeAsync("ERS");

        Assert.That(saved.IsSuccess, Is.True);
        Assert.That(exists.IsSuccess, Is.True);
        Assert.That(exists.Value, Is.True);
    }

    [Test]
    public async Task TryAddAsync_ReturnsFailureWhenOperationIsCancelled()
    {
        var store = new InMemoryCourseStore();

        var repository =
            new InMemoryCourseCreationRepository(store);

        using var source = new CancellationTokenSource();

        source.Cancel();

        var course = new Course(
            Guid.NewGuid(),
            "ERS",
            "Elementi razvoja softvera",
            "Opis");

        var result = await repository.TryAddAsync(
            course,
            source.Token);

        Assert.That(result.IsFailure, Is.True);

        Assert.That(
            result.Error,
            Is.EqualTo(CreateCourseErrorCodes.RequestCancelled));

        Assert.That(
            (await repository.TryExistsByCodeAsync("ERS")).Value,
            Is.False);
    }

    [Test]
    public async Task TryAddAsync_ReturnsFailureWhenCourseIsMissing()
    {
        var repository =
            new InMemoryCourseCreationRepository(
                new InMemoryCourseStore());

        var result = await repository.TryAddAsync(null);

        Assert.That(result.IsFailure, Is.True);

        Assert.That(
            result.Error,
            Is.EqualTo(CreateCourseErrorCodes.InvalidCourseData));
    }

    [Test]
    public async Task TryAddAsync_ReturnsFailureWhenStoreIsMissing()
    {
        var repository =
            new InMemoryCourseCreationRepository(null);

        var course = new Course(
            Guid.NewGuid(),
            "ERS",
            "Elementi razvoja softvera",
            "Opis");

        var result = await repository.TryAddAsync(course);

        Assert.That(result.IsFailure, Is.True);

        Assert.That(
            result.Error,
            Is.EqualTo(CreateCourseErrorCodes.CourseStorageUnavailable));
    }
}

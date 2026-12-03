
using System;
using System.Threading.Tasks;
using Domain.Courses;
using Infrastructure.Courses;
using NUnit.Framework;

namespace Tests.Infrastructure.Courses;

[TestFixture]
public sealed class InMemoryCourseRepositoryTests
{
    [Test]
    public async Task AddAsync_ThenGetByIdAsync_ReturnsCreatedCourse()
    {
        var store = new InMemoryCourseStore();
        var repository = new InMemoryCourseRepository(store);
        var course = new Course(Guid.NewGuid(), "ERS", "Elementi razvoja softvera");

        await repository.AddAsync(course);

        var result = await repository.GetByIdAsync(course.Id);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Code, Is.EqualTo("ERS"));
        Assert.That(result.Name, Is.EqualTo("Elementi razvoja softvera"));
    }

    [Test]
    public async Task UpdateAsync_ValidCourse_UpdatesStoredCourse()
    {
        var store = new InMemoryCourseStore();
        var repository = new InMemoryCourseRepository(store);
        var course = new Course(Guid.NewGuid(), "ERS", "Elementi razvoja softvera");

        await repository.AddAsync(course);

        var updatedCourse = await repository.GetByIdAsync(course.Id);
        Assert.That(updatedCourse, Is.Not.Null);

        var updateResult = updatedCourse!.Update(
            "ERS2", "Novi naziv", "Novi opis", new FakeCourseOfferingLookup());

        Assert.That(updateResult.IsSuccess, Is.True);

        var result = await repository.UpdateAsync(updatedCourse);

        Assert.That(result.IsSuccess, Is.True);

        var savedCourse = await repository.GetByIdAsync(course.Id);

        Assert.That(savedCourse, Is.Not.Null);
        Assert.That(savedCourse!.Code, Is.EqualTo("ERS2"));
        Assert.That(savedCourse.Name, Is.EqualTo("Novi naziv"));
        Assert.That(savedCourse.Description, Is.EqualTo("Novi opis"));
    }

    [Test]
    public async Task UpdateAsync_DuplicateCode_ReturnsFailure()
    {
        var store = new InMemoryCourseStore();
        var repository = new InMemoryCourseRepository(store);

        var firstCourse = new Course(Guid.NewGuid(), "ERS", "Predmet 1");
        var secondCourse = new Course(Guid.NewGuid(), "OIB", "Predmet 2");

        await repository.AddAsync(firstCourse);
        await repository.AddAsync(secondCourse);

        var courseToUpdate = await repository.GetByIdAsync(secondCourse.Id);
        Assert.That(courseToUpdate, Is.Not.Null);

        var updateResult = courseToUpdate!.Update(
            "ERS", "Predmet 2", "", new FakeCourseOfferingLookup());

        Assert.That(updateResult.IsSuccess, Is.True);

        var result = await repository.UpdateAsync(courseToUpdate);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("već postoji"));
    }

    [Test]
    public async Task GetByIdAsync_ReturnsCopy_NotStoredInstance()
    {
        var store = new InMemoryCourseStore();
        var repository = new InMemoryCourseRepository(store);
        var course = new Course(Guid.NewGuid(), "ERS", "Originalni naziv");

        await repository.AddAsync(course);

        var retrievedCourse = await repository.GetByIdAsync(course.Id);
        Assert.That(retrievedCourse, Is.Not.Null);

        var updateResult = retrievedCourse!.Update(
            "ERS", "Promenjeni naziv", "", new FakeCourseOfferingLookup());

        Assert.That(updateResult.IsSuccess, Is.True);

        var storedCourse = await repository.GetByIdAsync(course.Id);

        Assert.That(storedCourse, Is.Not.Null);
        Assert.That(storedCourse!.Name, Is.EqualTo("Originalni naziv"));
    }

    private sealed class FakeCourseOfferingLookup : ICourseOfferingLookup
    {
        public bool HasActiveOfferings(Guid courseId) => false;
    }
}

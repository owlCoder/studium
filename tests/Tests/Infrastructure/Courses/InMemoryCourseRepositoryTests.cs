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
        var creationRepository = new InMemoryCourseCreationRepository(store);
        var repository = new InMemoryCourseRepository(store);
        var course = new Course(Guid.NewGuid(), "ERS", "Elementi razvoja softvera");

        await creationRepository.AddAsync(course);

        var result = await repository.GetByIdAsync(course.Id);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Code, Is.EqualTo("ERS"));
        Assert.That(result.Name, Is.EqualTo("Elementi razvoja softvera"));
    }

    [Test]
    public async Task UpdateAsync_ValidCourse_UpdatesStoredCourse()
    {
        var store = new InMemoryCourseStore();
        var creationRepository = new InMemoryCourseCreationRepository(store);
        var repository = new InMemoryCourseRepository(store);
        var course = new Course(Guid.NewGuid(), "ERS", "Elementi razvoja softvera");

        await creationRepository.AddAsync(course);

        var updatedCourse = await repository.GetByIdAsync(course.Id);
        Assert.That(updatedCourse, Is.Not.Null);

        var updateResult = updatedCourse!.Update("ERS2", "Novi naziv", "Novi opis", new FakeCourseOfferingLookup());

        Assert.That(updateResult.IsSuccess, Is.True);

        await repository.UpdateAsync(updatedCourse);

        var savedCourse = await repository.GetByIdAsync(course.Id);

        Assert.That(savedCourse, Is.Not.Null);
        Assert.That(savedCourse!.Code, Is.EqualTo("ERS2"));
        Assert.That(savedCourse.Name, Is.EqualTo("Novi naziv"));
        Assert.That(savedCourse.Description, Is.EqualTo("Novi opis"));
    }

    [Test]
    public async Task UpdateAsync_DuplicateCode_ThrowsInvalidOperationException()
    {
        var store = new InMemoryCourseStore();
        var creationRepository = new InMemoryCourseCreationRepository(store);
        var repository = new InMemoryCourseRepository(store);

        var firstCourse = new Course(Guid.NewGuid(), "ERS", "Predmet 1");
        var secondCourse = new Course(Guid.NewGuid(), "OIB", "Predmet 2");

        await creationRepository.AddAsync(firstCourse);
        await creationRepository.AddAsync(secondCourse);

        var courseToUpdate = await repository.GetByIdAsync(secondCourse.Id);
        Assert.That(courseToUpdate, Is.Not.Null);

        var updateResult = courseToUpdate!.Update("ERS", "Predmet 2", "", new FakeCourseOfferingLookup());

        Assert.That(updateResult.IsSuccess, Is.True);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(async () => await repository.UpdateAsync(courseToUpdate));

        Assert.That(exception!.Message, Does.Contain("već postoji"));
    }

    [Test]
    public async Task GetByIdAsync_ReturnsCopy_NotStoredInstance()
    {
        var store = new InMemoryCourseStore();
        var creationRepository = new InMemoryCourseCreationRepository(store);
        var repository = new InMemoryCourseRepository(store);
        var course = new Course(Guid.NewGuid(), "ERS", "Originalni naziv");

        await creationRepository.AddAsync(course);

        var retrievedCourse = await repository.GetByIdAsync(course.Id);
        Assert.That(retrievedCourse, Is.Not.Null);

        var updateResult = retrievedCourse!.Update("ERS", "Promenjeni naziv", "", new FakeCourseOfferingLookup());

        Assert.That(updateResult.IsSuccess, Is.True);

        var storedCourse = await repository.GetByIdAsync(course.Id);

        Assert.That(storedCourse, Is.Not.Null);
        Assert.That(storedCourse!.Name, Is.EqualTo("Originalni naziv"));
    }

    private sealed class FakeCourseOfferingLookup : ICourseOfferingLookup
    {
        public bool HasOfferings(Guid courseId) => false;
    }
}

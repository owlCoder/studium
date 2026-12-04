
using System;
using System.Threading.Tasks;
using Application.Courses;
using Domain.Academic;
using Domain.Common;
using Domain.Courses;
using Infrastructure.Academic;
using Infrastructure.Courses;
using NUnit.Framework;

namespace Tests.Infrastructure.Academic;

[TestFixture]
public sealed class CourseUpdateOfferingIntegrationTests
{
    [Test]
    public async Task UpdateCourse_OfferingInPreparation_RejectsCodeChange()
    {
        var (handler, repository, course, offerings) = await CreateScenario();
        await AddOffering(course.Id, offerings, OfferingState.InPreparation);

        var result = await handler.HandleAsync(new UpdateCourseCommand(course.Id, "ERS2", "Novi naziv", "Novi opis"));
        var savedCourse = await repository.GetByIdAsync(course.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CourseErrorCodes.CourseCodeLocked));
        Assert.That(savedCourse!.Code, Is.EqualTo("ERS"));
    }

    [Test]
    public async Task UpdateCourse_ActiveOffering_RejectsCodeChange()
    {
        var (handler, repository, course, offerings) = await CreateScenario();
        await AddOffering(course.Id, offerings, OfferingState.Active);

        var result = await handler.HandleAsync(new UpdateCourseCommand(course.Id, "ERS2", "Novi naziv", "Novi opis"));
        var savedCourse = await repository.GetByIdAsync(course.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CourseErrorCodes.CourseCodeLocked));
        Assert.That(savedCourse!.Code, Is.EqualTo("ERS"));
    }

    [Test]
    public async Task UpdateCourse_CompletedOffering_RejectsCodeChange()
    {
        var (handler, repository, course, offerings) = await CreateScenario();
        await AddOffering(course.Id, offerings, OfferingState.Completed);

        var result = await handler.HandleAsync(new UpdateCourseCommand(course.Id, "ERS2", "Novi naziv", "Novi opis"));
        var savedCourse = await repository.GetByIdAsync(course.Id);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CourseErrorCodes.CourseCodeLocked));
        Assert.That(savedCourse!.Code, Is.EqualTo("ERS"));
    }

    [Test]
    public async Task UpdateCourse_OfferingInPreparation_AllowsNameAndDescriptionChange()
    {
        var (handler, repository, course, offerings) = await CreateScenario();
        await AddOffering(course.Id, offerings, OfferingState.InPreparation);

        var result = await handler.HandleAsync(new UpdateCourseCommand(course.Id, "ERS", "Novi naziv", "Novi opis"));
        var savedCourse = await repository.GetByIdAsync(course.Id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(savedCourse!.Code, Is.EqualTo("ERS"));
        Assert.That(savedCourse.Name, Is.EqualTo("Novi naziv"));
        Assert.That(savedCourse.Description, Is.EqualTo("Novi opis"));
    }

    [Test]
    public async Task UpdateCourse_ActiveOffering_AllowsNameAndDescriptionChange()
    {
        var (handler, repository, course, offerings) = await CreateScenario();
        await AddOffering(course.Id, offerings, OfferingState.Active);

        var result = await handler.HandleAsync(new UpdateCourseCommand(course.Id, "ERS", "Novi naziv", "Novi opis"));
        var savedCourse = await repository.GetByIdAsync(course.Id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(savedCourse!.Code, Is.EqualTo("ERS"));
        Assert.That(savedCourse.Name, Is.EqualTo("Novi naziv"));
        Assert.That(savedCourse.Description, Is.EqualTo("Novi opis"));
    }

    [Test]
    public async Task UpdateCourse_CompletedOffering_AllowsNameAndDescriptionChange()
    {
        var (handler, repository, course, offerings) = await CreateScenario();
        await AddOffering(course.Id, offerings, OfferingState.Completed);

        var result = await handler.HandleAsync(new UpdateCourseCommand(course.Id, "ERS", "Novi naziv", "Novi opis"));
        var savedCourse = await repository.GetByIdAsync(course.Id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(savedCourse!.Code, Is.EqualTo("ERS"));
        Assert.That(savedCourse.Name, Is.EqualTo("Novi naziv"));
        Assert.That(savedCourse.Description, Is.EqualTo("Novi opis"));
    }

    private static async Task<(UpdateCourseHandler Handler, InMemoryCourseRepository Repository, Course Course, InMemoryCourseOfferingRepository Offerings)> CreateScenario()
    {
        var store = new InMemoryCourseStore();
        var repository = new InMemoryCourseRepository(store);
        var offerings = new InMemoryCourseOfferingRepository();
        var course = new Course(Guid.NewGuid(), "ERS", "Elementi razvoja softvera");

        var creationRepository = new InMemoryCourseCreationRepository(store);
        await creationRepository.AddAsync(course);

        return (new UpdateCourseHandler(repository, offerings), repository, course, offerings);
    }

    private static async Task AddOffering(Guid courseId, InMemoryCourseOfferingRepository repository, OfferingState state)
    {
        var offering = CourseOffering.Create(Guid.NewGuid(), courseId, Guid.NewGuid()).Value!;
        Assert.That(await repository.TryAddAsync(offering), Is.True);

        if (state == OfferingState.Active || state == OfferingState.Completed)
            Assert.That(offering.ChangeState(OfferingState.Active).IsSuccess, Is.True);

        if (state == OfferingState.Completed)
            Assert.That(offering.ChangeState(OfferingState.Completed).IsSuccess, Is.True);
    }
}

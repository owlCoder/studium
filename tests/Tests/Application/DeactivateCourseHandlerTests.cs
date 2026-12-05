using Moq;
using NUnit.Framework;
using Application.Courses;
using Domain.Courses;
using Infrastructure.Courses;

namespace Tests.Application;

/// Testovi slučaja upotrebe deaktivacije predmeta (ST-003)
[TestFixture]
public sealed class DeactivateCourseHandlerTests
{
    private static Course ActiveErs() =>
        new(Guid.NewGuid(), "ERS", "Elementi razvoja softvera", "Opis predmeta");

    private static (DeactivateCourseHandler Handler, Mock<ICourseStatusRepository> Repository) Create(
        Course? stored)
    {
        var repository = new Mock<ICourseStatusRepository>();
        repository.Setup(x => x.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(stored);
        repository.Setup(x => x.SaveAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return (new DeactivateCourseHandler(repository.Object), repository);
    }

    // ---------- Pozitivni scenariji ----------

    [Test, Category("Pozitivan")]
    public async Task HandleAsync_DeactivatesActiveCourse_AndSavesIt()
    {
        var course = ActiveErs();
        var (handler, repository) = Create(course);

        var result = await handler.HandleAsync(new DeactivateCourseCommand(course.Id, Confirmed: true));

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(DeactivateCourseResult.Deactivated));
            Assert.That(course.IsActive, Is.False);
        });
        repository.Verify(x => x.FindByIdAsync(course.Id, It.IsAny<CancellationToken>()), Times.Once);
        repository.Verify(x => x.SaveAsync(course, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test, Category("Pozitivan")]
    public async Task HandleAsync_PreservesCatalogRecord_AndTouchesNothingElse()
    {
        // Primer ERS: postojeće evidencije ostaju. Handler čita i čuva samo taj jedan predmet.
        var course = ActiveErs();
        var id = course.Id;
        var (handler, repository) = Create(course);

        await handler.HandleAsync(new DeactivateCourseCommand(id, Confirmed: true));

        Assert.Multiple(() =>
        {
            Assert.That(course.Id, Is.EqualTo(id));
            Assert.That(course.Code, Is.EqualTo("ERS"));
            Assert.That(course.Name, Is.EqualTo("Elementi razvoja softvera"));
            Assert.That(course.Description, Is.EqualTo("Opis predmeta"));
        });
        repository.Verify(x => x.FindByIdAsync(id, It.IsAny<CancellationToken>()), Times.Once);
        repository.Verify(x => x.SaveAsync(course, It.IsAny<CancellationToken>()), Times.Once);
        repository.VerifyNoOtherCalls();
    }

    [Test, Category("Pozitivan")]
    public async Task Deactivate_ThenActivate_RestoresCourse_WithSameRecord()
    {
        // Ceo ciklus nad stvarnim memorijskim adapterom.
        var course = ActiveErs();
        var repository = new InMemoryCourseStatusRepository(new[] { course });
        var deactivate = new DeactivateCourseHandler(repository);
        var activate = new ActivateCourseHandler(repository);

        var deactivated = await deactivate.HandleAsync(new DeactivateCourseCommand(course.Id, true));
        bool activeAfterDeactivation = (await repository.FindByIdAsync(course.Id))!.IsActive;
        var activated = await activate.HandleAsync(course.Id);
        var stored = await repository.FindByIdAsync(course.Id);

        Assert.Multiple(() =>
        {
            Assert.That(deactivated, Is.EqualTo(DeactivateCourseResult.Deactivated));
            Assert.That(activeAfterDeactivation, Is.False);
            Assert.That(activated, Is.EqualTo(ActivateCourseResult.Activated));
            Assert.That(stored!.IsActive, Is.True);
            Assert.That(stored.Code, Is.EqualTo("ERS"));
            Assert.That(stored.Description, Is.EqualTo("Opis predmeta"));
        });
    }

    // ---------- Negativni scenariji ----------

    [Test, Category("Negativan")]
    public async Task HandleAsync_WithoutExplicitConfirmation_ChangesNothing()
    {
        var course = ActiveErs();
        var (handler, repository) = Create(course);

        var result = await handler.HandleAsync(new DeactivateCourseCommand(course.Id, Confirmed: false));

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(DeactivateCourseResult.ConfirmationRequired));
            Assert.That(course.IsActive, Is.True);
        });
        // Ništa nije ni pročitano ni sačuvano.
        repository.VerifyNoOtherCalls();
    }

    [Test, Category("Negativan")]
    public async Task HandleAsync_ReturnsNotFound_WhenCourseDoesNotExist()
    {
        var (handler, repository) = Create(stored: null);

        var result = await handler.HandleAsync(new DeactivateCourseCommand(Guid.NewGuid(), Confirmed: true));

        Assert.That(result, Is.EqualTo(DeactivateCourseResult.NotFound));
        repository.Verify(x => x.SaveAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test, Category("Negativan")]
    public async Task HandleAsync_DoesNotSave_WhenCourseIsAlreadyInactive()
    {
        var course = new Course(Guid.NewGuid(), "ERS", "Elementi razvoja softvera", isActive: false);
        var (handler, repository) = Create(course);

        var result = await handler.HandleAsync(new DeactivateCourseCommand(course.Id, Confirmed: true));

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(DeactivateCourseResult.AlreadyDeactivated));
            Assert.That(course.IsActive, Is.False);
        });
        repository.Verify(x => x.SaveAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test, Category("Negativan")]
    public void HandleAsync_DoesNotSwallowRepositoryFailure()
    {
        var repository = new Mock<ICourseStatusRepository>();
        repository.Setup(x => x.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Izvor podataka nije dostupan."));

        var handler = new DeactivateCourseHandler(repository.Object);

        Assert.That(
            async () => await handler.HandleAsync(new DeactivateCourseCommand(Guid.NewGuid(), true)),
            Throws.TypeOf<InvalidOperationException>());
    }
}

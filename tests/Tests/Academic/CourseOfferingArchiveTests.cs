using Application.Access;
using Application.Academic;
using Domain.Academic;
using Infrastructure.Academic;
using NUnit.Framework;

namespace Tests.Academic;

[TestFixture]
public class CourseOfferingArchiveTests
{
    private static readonly UserContext Admin = new(Guid.NewGuid(), UserRole.Administrator);

    private InMemoryCourseOfferingRepository _repository = null!;
    private ArchiveCourseOfferingHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new InMemoryCourseOfferingRepository();
        _handler = new ArchiveCourseOfferingHandler(_repository);
    }

    // Pravi izvođenje u traženom stanju i upisuje ga u repozitorijum
    private async Task<CourseOffering> AddOfferingInStateAsync(OfferingState state)
    {
        var created = CourseOffering.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Assert.That(created.IsSuccess, Is.True, created.Error);
        var offering = created.Value!;

        if (state is OfferingState.Active or OfferingState.Completed)
        {
            Assert.That(offering.ChangeState(OfferingState.Active).IsSuccess, Is.True);
        }

        if (state == OfferingState.Completed)
        {
            Assert.That(offering.ChangeState(OfferingState.Completed).IsSuccess, Is.True);
        }

        Assert.That(await _repository.TryAddAsync(offering), Is.True);
        return offering;
    }

    [Test]
    public async Task Archive_CompletedOffering_IsArchived()
    {
        var offering = await AddOfferingInStateAsync(OfferingState.Completed);

        var result = await _handler.HandleAsync(new ArchiveCourseOfferingCommand(Admin, offering.Id));

        Assert.That(result.IsSuccess, Is.True, result.Error);
        var stored = (await _repository.ListByIdAsync(offering.Id)).Single();
        Assert.That(stored.IsArchived, Is.True);
    }

    [Test]
    public async Task Archive_KeepsOfferingData()
    {
        var offering = await AddOfferingInStateAsync(OfferingState.Completed);

        await _handler.HandleAsync(new ArchiveCourseOfferingCommand(Admin, offering.Id));

        // Arhiviranje ne briše izvođenje niti menja njegove podatke
        var stored = (await _repository.ListByIdAsync(offering.Id)).Single();
        Assert.That(stored.CourseId, Is.EqualTo(offering.CourseId));
        Assert.That(stored.AcademicYearId, Is.EqualTo(offering.AcademicYearId));
        Assert.That(stored.State, Is.EqualTo(OfferingState.Completed));
    }

    [Test]
    public async Task Archive_InPreparationOffering_IsRejected()
    {
        var offering = await AddOfferingInStateAsync(OfferingState.InPreparation);

        var result = await _handler.HandleAsync(new ArchiveCourseOfferingCommand(Admin, offering.Id));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("samo završeno").And.Contain("U pripremi"));
        var stored = (await _repository.ListByIdAsync(offering.Id)).Single();
        Assert.That(stored.IsArchived, Is.False);
    }

    [Test]
    public async Task Archive_ActiveOffering_IsRejected()
    {
        var offering = await AddOfferingInStateAsync(OfferingState.Active);

        var result = await _handler.HandleAsync(new ArchiveCourseOfferingCommand(Admin, offering.Id));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Does.Contain("samo završeno").And.Contain("Aktivno"));
        var stored = (await _repository.ListByIdAsync(offering.Id)).Single();
        Assert.That(stored.IsArchived, Is.False);
    }

    [Test]
    public async Task Archive_AlreadyArchived_IsRejected()
    {
        var offering = await AddOfferingInStateAsync(OfferingState.Completed);
        await _handler.HandleAsync(new ArchiveCourseOfferingCommand(Admin, offering.Id));

        var result = await _handler.HandleAsync(new ArchiveCourseOfferingCommand(Admin, offering.Id));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Izvođenje je već arhivirano."));
    }

    [Test]
    public async Task Archive_NonExistingOffering_IsRejected()
    {
        var result = await _handler.HandleAsync(new ArchiveCourseOfferingCommand(Admin, Guid.NewGuid()));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Izvođenje ne postoji."));
    }

    [Test]
    public async Task Archive_ByTeacher_IsRejectedAndNotArchived()
    {
        var offering = await AddOfferingInStateAsync(OfferingState.Completed);
        var teacher = new UserContext(Guid.NewGuid(), UserRole.Teacher);

        var result = await _handler.HandleAsync(new ArchiveCourseOfferingCommand(teacher, offering.Id));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Samo administrator može arhivirati izvođenje."));
        var stored = (await _repository.ListByIdAsync(offering.Id)).Single();
        Assert.That(stored.IsArchived, Is.False);
    }
}
